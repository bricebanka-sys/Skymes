using System;
using Core.Entities;
using Core.Extensions;
using Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Stripe;

namespace Infrastructure.Services;

public class PaymentService : IPaymentService
{
    private readonly IConfiguration config;
    private readonly ICartService cartService;
    private readonly IUnitOfWork unit;

    public PaymentService(IConfiguration config, ICartService cartService, IUnitOfWork unit)
    {
        this.config = config;
        this.cartService = cartService;
        this.unit = unit;

        StripeConfiguration.ApiKey = config["StripeSettings:SecretKey"];
    }


  public async Task<ShoppingCart?> CreateOrUpdatePaymentIntent(string cartId)
    {

        var cart = await cartService.GetCartAsync(cartId);
        if (cart is null) return null;

        var shippingPrice = await GetShippingPriceAsync(cart) ?? 0;

        await ValidateCartItemsInCartAsync(cart);

        var subtotal = CalculateSubtotal(cart);

        if (cart.Coupon != null)
        {
            subtotal = await DiscountCalculator.ApplyDiscountAsync(cart.Coupon, subtotal);
        }

        var total = subtotal + shippingPrice;

        await CreateUpdatePaymentIntentAsync(cart, total);

        await cartService.SetCartAsync(cart);

        return cart;
    }

    private static async Task CreateUpdatePaymentIntentAsync(ShoppingCart cart, long total)
    {
        var service = new PaymentIntentService();

        if (string.IsNullOrEmpty(cart.PaymentIntentId))
        {
            var options = new PaymentIntentCreateOptions
            {
                Amount = total,
                Currency = "eur",
                PaymentMethodTypes = ["card"],
                Metadata = new Dictionary<string, string>
                {
                    { "cartId", cart.Id }
                }
            };

            var intent = await service.CreateAsync(options);
            cart.PaymentIntentId = intent.Id;
            cart.ClientSecret = intent.ClientSecret;
        }
        else
        {
            try
            {
                var options = new PaymentIntentUpdateOptions
                {
                    Amount = total,
                    Metadata = new Dictionary<string, string>
                    {
                        { "cartId", cart.Id }
                    }
                };

                await service.UpdateAsync(cart.PaymentIntentId, options);
            }
            catch (StripeException)
            {
                cart.PaymentIntentId = null;
                cart.ClientSecret = null;

                var createOptions = new PaymentIntentCreateOptions
                {
                    Amount = total,
                    Currency = "eur",
                    PaymentMethodTypes = ["card"],
                    Metadata = new Dictionary<string, string>
                    {
                        { "cartId", cart.Id }
                    }
                };

                var intent = await service.CreateAsync(createOptions);
                cart.PaymentIntentId = intent.Id;
                cart.ClientSecret = intent.ClientSecret;
            }
        }
    }


    private static long CalculateSubtotal(ShoppingCart cart)
    {
        var itemTotal = cart.Items.Sum(x => x.Quantity * x.Price);
        return Money.ToCents(itemTotal);
    }

    private async Task ValidateCartItemsInCartAsync(ShoppingCart cart)
    {
        foreach (var item in cart.Items)
        {
            var productItem = await unit.Repository<Core.Entities.Product>()
                .GetByIdAsync(item.ProductId)
                ?? throw new Exception("Problem getting product in cart");

            if (item.Price != productItem.Price)
            {
                item.Price = productItem.Price;
            }
        }
    }

    private async Task<long?> GetShippingPriceAsync(ShoppingCart cart)
    {
        if (cart.DeliveryMethodId.HasValue)
        {
            var deliveryMethod = await unit.Repository<DeliveryMethod>()
                .GetByIdAsync((int)cart.DeliveryMethodId)
                ?? throw new Exception("Problem with delivery method");

            return Money.ToCents(deliveryMethod.Price);
        }

        return null;
    }


    public async Task<string> RefundPayment(string paymentIntentId)
    {
        var refundOptions = new RefundCreateOptions
        {
            PaymentIntent = paymentIntentId
        };

        var refundService = new RefundService();
        var result = await refundService.CreateAsync(refundOptions);

        return result.Status;
    }
}
