using System;

namespace API.Controllers;

using API.DTOs;
using API.Extensions;
using Core.Entities;
using Core.Entities.OrderAggregate;
using Core.Interfaces;
using Core.Specifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Authorize]
public class OrdersController(IOrderService orderService, IUnitOfWork unit) : BaseApiController
{

  [HttpPost]
  public async Task<ActionResult<Order>> CreateOrder(CreateOrderDto orderDto)
  {
    var email = User.GetEmail();


    var order = await orderService.CreateOrderFromCart(
        orderDto.CartId,
        orderDto.ShippingAddress,
        orderDto.PaymentSummary,
        email

    );

    if (order == null)
    {
        return BadRequest("Problem creating order. If your card was charged, please contact customer support.");
    }

    return order;


  }


    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetOrdersForUser()
    {
        var email = User.GetEmail();

        var spec = new OrderSpecification(email);

        var orders = await unit.Repository<Order>().ListAsync(spec);

        var ordersToReturn = orders.Select(o => o.ToDto()).ToList();

        return Ok(ordersToReturn);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetOrderById(int id)
    {
        var email = User.GetEmail();

        var spec = new OrderSpecification(email, id);

        var order = await unit.Repository<Order>().GetEntityWithSpec(spec);

        if (order == null) return NotFound();

        return order.ToDto();
    }

}
