using System;
using Core.Entities;
using Core.Extensions;
using Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Stripe;

namespace Infrastructure.Services;

public class PaymentService(IConfiguration config, 
ICartService cartService, 
IUnitOfWork unit) : IPaymentService
{
  public async Task<ShoppingCart?> CreateOrUpdatePaymentIntent(string cartId)
  {
    StripeConfiguration.ApiKey = config["StripeSettings:SecretKey"];

      var cart = await cartService.GetCartAsync(cartId);
      if (cart is null) return null;

      long shippingPrice = 0;

      if (cart.DeliveryMethodId.HasValue)
      {
          var deliveryMethod = await unit.Repository<DeliveryMethod>().GetByIdAsync((int)cart.DeliveryMethodId);
          if (deliveryMethod is null) return null;

          shippingPrice = Money.ToCents(deliveryMethod.Price);
      }

      foreach (var item in cart.Items)
      {
          var productItem = await unit.Repository<Core.Entities.Product>().GetByIdAsync(item.ProductId);
          if (productItem is null) return null;

          if (item.Price != productItem.Price)
          {
              item.Price = productItem.Price;
          }
      }

      var paymentIntentService = new PaymentIntentService();

      var subtotal = Money.ToCents(cart.Items.Sum(x => x.Quantity * x.Price));


      var amount = subtotal + shippingPrice;

      if (string.IsNullOrEmpty(cart.PaymentIntentId))
      {
          var options = new PaymentIntentCreateOptions
          {
              Amount = amount,
              Currency = "eur",
              PaymentMethodTypes = ["card"],
              Metadata = new Dictionary<string, string>
              {
                { "cartId", cart.Id }
              }
          };

          var intent = await paymentIntentService.CreateAsync(options);
          cart.PaymentIntentId = intent.Id;
          cart.ClientSecret = intent.ClientSecret;
      }
      else
      {
         // Ajustement ici : repli sur CreateAsync si le PaymentIntent existant est introuvable chez Stripe
          try
          {
              var options = new PaymentIntentUpdateOptions
              {
                  Amount = amount,
                  Metadata = new Dictionary<string, string>
                  {
                    { "cartId", cart.Id }
                  }
              };

              await paymentIntentService.UpdateAsync(cart.PaymentIntentId, options);
          }
          catch (StripeException)
          {
              cart.PaymentIntentId = null;
              cart.ClientSecret = null;

              var createOptions = new PaymentIntentCreateOptions
              {
                  Amount = amount,
                  Currency = "eur",
                  PaymentMethodTypes = ["card"]
              };

              var intent = await paymentIntentService.CreateAsync(createOptions);
              cart.PaymentIntentId = intent.Id;
              cart.ClientSecret = intent.ClientSecret;
          }
      }

      await cartService.SetCartAsync(cart);

      return cart;
  }
}
