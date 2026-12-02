using System.ComponentModel.DataAnnotations;
using ECommerce.Api.Identity;
using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Features;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;
using ECommerce.Persistence.Contexts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/products/{id:guid}")]
public sealed class ProductInventoryController(IMediator mediator) : ControllerBase
{
    [HttpGet("qr")]
    [RolePermissionFilter(Permissions.ProductRead)]
    public async Task<IActionResult> Qr(Guid id, CancellationToken ct)
    {
        if (await mediator.Send(new GetProductQuery(id), ct) is null) return NotFound();
        using var data = QRCodeGenerator.GenerateQrCode($"ecommerce:product:{id:D}", QRCodeGenerator.ECCLevel.M);
        using var image = new PngByteQRCode(data);
        return File(image.GetGraphic(8), "image/png");
    }

    [HttpGet("inventory")]
    [RolePermissionFilter(Permissions.ProductStock)]
    public async Task<IActionResult> Inventory(Guid id, CancellationToken ct) =>
        await mediator.Send(new GetProductQuery(id), ct) is { } product ? Ok(product.ToInventory()) : NotFound();

    [HttpPut("stock")]
    [RolePermissionFilter(Permissions.ProductStock)]
    public async Task<IActionResult> SetStock(Guid id, SetStockRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new SetStockCommand(id, request.Stock!.Value, request.ExpectedStock!.Value), ct);
        if (result is null) return NotFound();
        return result.Changed ? Ok(result.Product) : Conflict(new { message = "Stok değişti. Güncel değeri kontrol edin.", product = result.Product });
    }
}

public sealed record InventoryView(Guid Id, string Name, int Stock);
public sealed record SetStockRequest([Required, Range(0, int.MaxValue)] int? Stock,
    [Required, Range(0, int.MaxValue)] int? ExpectedStock);
public sealed record SetStockResult(InventoryView Product, bool Changed);
public sealed record SetStockCommand(Guid Id, int Stock, int ExpectedStock) : ICommand<SetStockResult?>;

public sealed class SetStockHandler(ECommerceDbContext db, IProductSideEffects effects, IProductChangePublisher events)
    : IRequestHandler<SetStockCommand, SetStockResult?>
{
    public async Task<SetStockResult?> Handle(SetStockCommand command, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var rows = await db.Products.Where(product => product.Id == command.Id && product.Stock == command.ExpectedStock)
            .ExecuteUpdateAsync(setters => setters.SetProperty(product => product.Stock, command.Stock)
                .SetProperty(product => product.UpdatedDate, now), ct);
        var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(product => product.Id == command.Id, ct);
        if (product is null) return null;
        if (rows == 1)
        {
            await effects.SavedAsync(product, CancellationToken.None);
            await events.PublishAsync(product.Id, ProductChange.Updated);
        }
        return new(product.ToInventory(), rows == 1);
    }
}

internal static class InventoryMapping
{
    public static InventoryView ToInventory(this Product product) => new(product.Id, product.Name, product.Stock);
}
