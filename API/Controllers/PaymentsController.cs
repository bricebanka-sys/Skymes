using System;
using Core.Entities;
using Core.Entities.OrderAggregate;
using Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe;

namespace API.Controllers;

public class PaymentsController(
  IPaymentService paymentService,
  IUnitOfWork unit,
  IConfiguration config,
  ILogger<PaymentsController> logger,
  IOrderService orderService
) : BaseApiController
{

  private readonly string _whSecret = config["StripeSettings:WhSecret"]
        ?? throw new InvalidOperationException("Stripe webhook secret not configured");
  [Authorize]
  [HttpPost("{cartId}")]
  public async Task<ActionResult<ShoppingCart>> CreateOrUpdatePaymentIntent(string cartId)
  {
      var cart = await paymentService.CreateOrUpdatePaymentIntent(cartId);

      if (cart is null)
          return BadRequest("Problem with your cart");

      return Ok(cart);
  }

  [HttpGet("delivery-methods")]
  public async Task<ActionResult<IReadOnlyList<DeliveryMethod>>> GetDeliveryMethods()
  {
      return Ok(await unit.Repository<DeliveryMethod>().ListAllAsync());
  }

  [AllowAnonymous]
  [HttpPost("webhook")]
  public async Task<IActionResult> StripeWebhook()
  {
    var json = await new StreamReader(Request.Body).ReadToEndAsync();

    try
    {
        var stripeEvent = EventUtility.ConstructEvent(
            json,
            Request.Headers["Stripe-Signature"],
            _whSecret,
            throwOnApiVersionMismatch: false
        );

        if (stripeEvent.Type == "charge.succeeded" && stripeEvent.Data.Object is Charge charge)
        {
            await HandleChargeSucceeded(charge);
        }

        return Ok();
    }
    catch (StripeException ex)
    {
        logger.LogError(ex, "Stripe webhook signature verification failed");
        return BadRequest(ex.Message);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An unexpected error occurred while processing Stripe webhook");
        return StatusCode(StatusCodes.Status500InternalServerError, "Webhook error");
    }
  }

  private async Task HandleChargeSucceeded(Charge charge)
  {
    var cartId = charge.Metadata.GetValueOrDefault("cartId");
    var card = charge.PaymentMethodDetails?.Card;
    var buyerEmail = charge.BillingDetails?.Email;

    if (cartId == null || card == null || charge.Shipping == null || buyerEmail == null)
    {
        logger.LogWarning(
            "Charge {ChargeId} succeeded but missing required data to create an order",
            charge.Id
        );
        return;
    }

    var shippingAddress = new ShippingAddress
    {
        Name = charge.Shipping.Name,
        Line1 = charge.Shipping.Address.Line1,
        Line2 = charge.Shipping.Address.Line2,
        City = charge.Shipping.Address.City,
        State = charge.Shipping.Address.State,
        PostalCode = charge.Shipping.Address.PostalCode,
        Country = charge.Shipping.Address.Country
    };

    var paymentSummary = new PaymentSummary
    {
        Last4 = int.Parse(card.Last4),
        Brand = card.Brand,
        ExpMonth = (int)card.ExpMonth,
        ExpYear = (int)card.ExpYear
    };

    var order = await orderService.CreateOrderFromCart(
        cartId,
        shippingAddress,
        paymentSummary,
        buyerEmail,
        (charge.PaymentIntentId, charge.Amount)
    );

    if (order == null)
    {
        logger.LogWarning(
            "Charge {ChargeId} succeeded, but no order could be created",
            charge.Id
        );
        return;
    }

    var orderTotalInCents = (long)Math.Round(
        order.GetTotal() * 100,
        MidpointRounding.AwayFromZero);

    if (orderTotalInCents != charge.Amount)
    {
        logger.LogWarning(
            "Order {OrderId}: total {Expected} cents does not match Stripe charge {Received} cents",
            order.Id, orderTotalInCents, charge.Amount);

        order.Status = OrderStatus.PaymentMismatch;
    }
    else
    {
        order.Status = OrderStatus.PaymentReceived;
    }

    await unit.Complete();
  }
}
