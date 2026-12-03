using System;
using Core.Entities;

namespace Infrastructure.Services;

public static class DiscountCalculator
{

  /// <summary>
  /// Retourne le montant (en centimes) après application du coupon.
  /// Utilisée par PaymentService ET OrderService pour garantir des montants identiques.
  /// </summary>

    public static async Task<long> ApplyDiscountAsync(AppCoupon appCoupon, long amountInCents)
    {
        var couponService = new Stripe.CouponService();
        var coupon = await couponService.GetAsync(appCoupon.CouponId);

        if (coupon.AmountOff.HasValue)
        {
            // Stripe fournit AmountOff déjà en centimes : aucune conversion
            amountInCents -= coupon.AmountOff.Value;
        }

        if (coupon.PercentOff.HasValue)
        {
            var discount = amountInCents * (coupon.PercentOff.Value / 100m);
            amountInCents -= (long)Math.Round(discount, MidpointRounding.AwayFromZero);
        }

        return Math.Max(0, amountInCents);
    }
}
