using ECommerce.Application.Features;
using ECommerce.Application.Messaging;
using Microsoft.AspNetCore.Authorization;
using ECommerce.Api.Contracts;
using ECommerce.Api.Filters;
using ECommerce.Api.Identity;
using ECommerce.Api.Services;
using System.ComponentModel.DataAnnotations;
using ECommerce.Application.Abstractions.Services;
using ECommerce.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

/// <summary>Sipariş ve ürün ilişkisi isteklerini servise yönlendirir.</summary>
[ApiController]
[Route("api/orders")]
public sealed class OrdersController(IMediator mediator) : ControllerBase
{
    [HttpGet("paged")]
    [RolePermissionFilter(Permissions.OrderRead)]
    public async Task<ActionResult<OrderManagementPage>> Paged(
        [FromQuery, Range(1, 100000)] int page = 1, [FromQuery, Range(1, 50)] int pageSize = 10,
        [FromQuery, StringLength(100)] string? search = null, [FromQuery] bool? completed = null,
        CancellationToken ct = default) =>
        Ok(await mediator.Send(new GetOrderManagementPage(page, pageSize, search, completed), ct));

    [HttpPost("{id:guid}/complete")]
    [RolePermissionFilter(Permissions.OrderComplete)]
    public async Task<ActionResult<CompletedOrder>> Complete(Guid id, CancellationToken ct) =>
        await mediator.Send(new CompleteOrderCommand(id), ct) is { } order ? Ok(order) : NotFound();

    /// <summary>Siparişleri ürün kimlikleriyle listeler.</summary>
    [HttpGet]
    [RolePermissionFilter(Permissions.OrderRead)]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> GetOrders(
        CancellationToken cancellationToken)
    {
        var orders = await mediator.Send(new GetOrdersQuery(), cancellationToken);
        return Ok(orders.Select(ToResponse).ToArray());
    }

    /// <summary>Guid kimliğiyle siparişi getirir.</summary>
    [HttpGet("{id:guid}")]
    [RolePermissionFilter(Permissions.OrderRead)]
    public async Task<ActionResult<OrderResponse>> GetOrder(Guid id, CancellationToken cancellationToken)
    {
        var order = await mediator.Send(new GetOrderQuery(id), cancellationToken);
        return order is null ? NotFound() : Ok(ToResponse(order));
    }
    /// <summary>Mevcut müşteri ve ürünlerle yeni sipariş oluşturur.</summary>
    [HttpPost]
    [RolePermissionFilter(Permissions.OrderWrite)]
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
    [RolePermissionFilter(Permissions.OrderWrite)]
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
            order.BasketId.HasValue ? order.Lines.Select(line => line.ProductId).ToArray()
                : order.Products.Select(product => product.Id).ToArray(),
            order.CreatedDate, order.UpdatedDate, order.BasketId,
            order.Lines.Select(line => new OrderLineResponse(line.ProductId, line.ProductName,
                line.Quantity, line.UnitPrice)).ToArray(),
            order.BasketId.HasValue ? order.Lines.Sum(line => (decimal)line.Quantity * line.UnitPrice) : null,
            order.CompletedAt, order.Customer?.Name,
            order.BasketId.HasValue ? [] : order.Products.Select(product => product.Name).ToArray());
}
