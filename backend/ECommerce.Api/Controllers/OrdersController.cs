using ECommerce.Application.Features;
using ECommerce.Application.Messaging;
using Microsoft.AspNetCore.Authorization;
using ECommerce.Api.Contracts;
using ECommerce.Api.Filters;
using ECommerce.Application.Abstractions.Services;
using ECommerce.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

/// <summary>Sipariş ve ürün ilişkisi isteklerini servise yönlendirir.</summary>
[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/orders")]
public sealed class OrdersController(IMediator mediator) : ControllerBase
{
    /// <summary>Siparişleri ürün kimlikleriyle listeler.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> GetOrders(
        CancellationToken cancellationToken)
    {
        var orders = await mediator.Send(new GetOrdersQuery(), cancellationToken);
        return Ok(orders.Select(ToResponse).ToArray());
    }

    /// <summary>Guid kimliğiyle siparişi getirir.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderResponse>> GetOrder(Guid id, CancellationToken cancellationToken)
    {
        var order = await mediator.Send(new GetOrderQuery(id), cancellationToken);
        return order is null ? NotFound() : Ok(ToResponse(order));
    }
    /// <summary>Mevcut müşteri ve ürünlerle yeni sipariş oluşturur.</summary>
    [HttpPost]
    [TypeFilter(typeof(ValidationFilter<OrderRequest>))]
    public async Task<ActionResult<OrderResponse>> CreateOrder(
        OrderRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var order = await mediator.Send(new CreateOrderCommand(new Order
                {
                    CustomerId = request.CustomerId,
                    Description = request.Description,
                    Address = request.Address
                },
                request.ProductIds), cancellationToken);
            return StatusCode(StatusCodes.Status201Created, ToResponse(order));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(exception.Message);
        }
    }

    /// <summary>Mevcut siparişi ve ürün ilişkilerini günceller.</summary>
    [HttpPut("{id:guid}")]
    [TypeFilter(typeof(ValidationFilter<OrderRequest>))]
    public async Task<ActionResult<OrderResponse>> UpdateOrder(
        Guid id, OrderRequest request, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Sipariş kimliği boş Guid olamaz.");
        }

        try
        {
            var order = await mediator.Send(new UpdateOrderCommand(id,
                new Order
                {
                    CustomerId = request.CustomerId,
                    Description = request.Description,
                    Address = request.Address
                },
                request.ProductIds), cancellationToken);
            return order is null ? NotFound() : Ok(ToResponse(order));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(exception.Message);
        }
    }

    private static OrderResponse ToResponse(Order order) =>
        new(order.Id, order.CustomerId, order.Description, order.Address,
            order.Products.Select(product => product.Id).ToArray(),
            order.CreatedDate, order.UpdatedDate);
}
