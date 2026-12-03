using System;
using Core.Entities;
using Core.Entities.OrderAggregate;
using Core.Extensions;
using Core.Interfaces;
using Core.Specifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Stripe;

namespace Infrastructure.Services;

public class OrderService(
    ICartService cartService,
    IUnitOfWork unit,
    IConfiguration config) : IOrderService
{
  public async Task<Order?> CreateOrderFromCart(string cartId, ShippingAddress shippingAddress, PaymentSummary paymentSummary, string buyerEmail, (string paymentIntentId, long AmountInCents)? verifiedPayment = null)
  {
    if (verifiedPayment != null)
    {
        var existingOrderSpec = new OrderSpecification(verifiedPayment.Value.paymentIntentId, isPaymentIntent: true);
        var existingOrder = await unit.Repository<Order>().GetEntityWithSpec(existingOrderSpec);
        if (existingOrder != null) return existingOrder;
    }

    
    var cart = await cartService.GetCartAsync(cartId);


    if (cart?.PaymentIntentId == null || cart.DeliveryMethodId == null) return null;

    var paidAmountInCents = verifiedPayment?.AmountInCents
            ?? await GetSucceededAmount(cart.PaymentIntentId);

    if (paidAmountInCents == null)
    {
        return null;
    }

    var items = new List<OrderItem>();

    foreach (var item in cart.Items)
    {
        var productItem = await unit.Repository<Core.Entities.Product>().GetByIdAsync(item.ProductId);

        if (productItem == null) return null;

        var itemOrdered = new ProductItemOrdered
        {
            ProductId = item.ProductId,
            ProductName = item.ProductName,
            PictureUrl = item.PictureUrl
        };

        var orderItem = new OrderItem
        {
            ItemOrdered = itemOrdered,
            Price = productItem.Price,
            Quantity = item.Quantity
        };

        items.Add(orderItem);
    }

    var deliveryMethod = await unit.Repository<DeliveryMethod>().GetByIdAsync((int)cart.DeliveryMethodId);

    if (deliveryMethod == null) return null;

    var subtotal = Money.ToCents(items.Sum(x => x.Quantity * x.Price));
    var shippingPrice = Money.ToCents(deliveryMethod.Price);

    // La remise est recalculée côté serveur, avec la même fonction que PaymentService
    StripeConfiguration.ApiKey = config["StripeSettings:SecretKey"];

    var discountedSubtotal = cart.Coupon != null
        ? await DiscountCalculator.ApplyDiscountAsync(cart.Coupon, subtotal)
        : subtotal;

    var discountInCents = subtotal - discountedSubtotal;
    var expectedAmount = discountedSubtotal + shippingPrice;

    Console.WriteLine($"[ORDER] subtotal={subtotal} discounted={discountedSubtotal} shipping={shippingPrice} expected={expectedAmount} paid={paidAmountInCents}");

    if (expectedAmount != paidAmountInCents)
    {
        return null;
    }

    

    var order = new Order
    {
        OrderItems = items,
        DeliveryMethod = deliveryMethod,
        ShippingAddress = shippingAddress,
        Subtotal = Money.FromCents(subtotal),
        Discount = Money.FromCents(discountInCents),
        PaymentSummary = paymentSummary,
        PaymentIntentId = cart.PaymentIntentId,
        BuyerEmail = buyerEmail,
        Status = OrderStatus.PaymentReceived
    };

    unit.Repository<Order>().Add(order);

    try
    {
      await unit.Complete();
      await cartService.DeleteCartAsync(cartId);
      return order;
        
    }
    catch (DbUpdateException)
    {
      var concurrentOrderSpec = new OrderSpecification(cart.PaymentIntentId, isPaymentIntent: true);
      return await unit.Repository<Order>().GetEntityWithSpec(concurrentOrderSpec);
    }
  }

  private async Task<long?> GetSucceededAmount(string paymentIntentId)
  {
    StripeConfiguration.ApiKey = config["StripeSettings:SecretKey"];

    var service = new PaymentIntentService();
    var intent = await service.GetAsync(paymentIntentId);

    if (intent.Status == "succeeded")
    {
        return intent.Amount;
    }

    return null;
  }
}
