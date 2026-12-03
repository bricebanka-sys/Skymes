using System;
using Core.Entities;
using Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

public class CouponsController(ICouponService couponService) : BaseApiController
{
  [HttpGet("{code}")]
  public async Task<ActionResult<AppCoupon>> ValidateCoupon(string code)
  {
      if (string.IsNullOrWhiteSpace(code))
      {
          return BadRequest("Invalid coupon");
      }

      var coupon = await couponService.GetCouponFromPromoCode(code);

      if (coupon == null)
      {
          return BadRequest("Invalid  voucher code");
      }

      return Ok(coupon);
  }
}
