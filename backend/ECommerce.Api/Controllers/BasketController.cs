using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Features;
using ECommerce.Application.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/basket")]
public sealed class BasketController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BasketView>> Get(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await mediator.Send(new GetBasketQuery(userId), ct));
    }

    [HttpPost("items")]
    public async Task<ActionResult<BasketView>> Add(AddBasketItemRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (request.ProductId == Guid.Empty) return BadRequest("Ürün kimliği gereklidir.");
        return Ok(await mediator.Send(new AddBasketItemCommand(userId, request.ProductId, request.Quantity), ct));
    }

    [HttpPut("items/{itemId:guid}")]
    public async Task<ActionResult<BasketView>> Update(Guid itemId, BasketQuantityRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await mediator.Send(new UpdateBasketItemCommand(userId, itemId, request.Quantity), ct));
    }

    [HttpDelete("items/{itemId:guid}")]
    public async Task<ActionResult<BasketView>> Remove(Guid itemId, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await mediator.Send(new RemoveBasketItemCommand(userId, itemId), ct));
    }

    [HttpPost("checkout")]
    public async Task<ActionResult<CheckoutReceipt>> Checkout(CheckoutRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (request.BasketId == Guid.Empty) return BadRequest("Sepet kimliği gereklidir.");
        if (request.ExpectedTotal is not decimal total || total < 0) return BadRequest("Sepet toplamı gereklidir.");
        var receipt = await mediator.Send(new CheckoutBasketCommand(userId, User.Identity?.Name ?? "Mağaza müşterisi",
            request.BasketId, request.Address.Trim(), request.Note?.Trim(), total), ct);
        return Ok(receipt);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId != Guid.Empty;
}

public sealed record AddBasketItemRequest(Guid ProductId, [Range(1, int.MaxValue)] int Quantity);
public sealed record BasketQuantityRequest([Range(1, int.MaxValue)] int Quantity);
public sealed record CheckoutRequest(Guid BasketId, [Required, StringLength(1000)] string Address,
    [StringLength(1000)] string? Note, decimal? ExpectedTotal);
