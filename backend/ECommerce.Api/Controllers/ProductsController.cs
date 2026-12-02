using ECommerce.Application.Features;
using ECommerce.Application.Messaging;
using Microsoft.AspNetCore.Authorization;
using ECommerce.Api.Contracts;
using ECommerce.Api.Filters;
using ECommerce.Api.Identity;
using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

/// <summary>Ürün isteklerini Application sözleşmelerine yönlendirir.</summary>
[ApiController]
[Route("api/products")]
public sealed class ProductsController(
    IMediator mediator,
    IProductSearchIndex searchIndex,
    ILogger<ProductsController> logger) : ControllerBase
{
    /// <summary>Veritabanındaki ürünleri listeler.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductResponse>>> GetProducts(CancellationToken cancellationToken)
    {
        var products = await mediator.Send(new GetProductsQuery(), cancellationToken);
        return Ok(products.Select(ToResponse).ToArray());
    }

    /// <summary>Ürünleri toplam kayıt sayısıyla birlikte sayfa sayfa getirir.</summary>
    [HttpGet("paged")]
    public async Task<ActionResult<ProductPageResponse>> GetProductsPage(
        [FromQuery] ProductPageRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetProductsPageQuery(request.Page, request.PageSize), cancellationToken);
        return Ok(new ProductPageResponse(
            result.Items.Select(ToResponse).ToArray(), result.TotalCount,
            result.Page, result.PageSize));
    }

    /// <summary>Elasticsearch üzerinde ürün adı, fiyat ve stokla arama yapar.</summary>
    [HttpGet("search")]
    public async Task<ActionResult<ProductPageResponse>> SearchProducts(
        [FromQuery] ProductSearchRequest request, CancellationToken cancellationToken)
    {
        if (!searchIndex.Enabled)
            return StatusCode(503, "Elasticsearch araması etkin değil.");
        if (request.MinPrice > request.MaxPrice)
            return BadRequest("MinPrice, MaxPrice değerinden büyük olamaz.");
        if (((long)request.Page - 1) * request.PageSize + request.PageSize > 10_000)
            return BadRequest("En fazla ilk 10.000 sonuç sayfalanabilir.");

        try
        {
            var result = await mediator.Send(new SearchProductsQuery(new ProductSearchQuery(
                request.Name, request.MinPrice, request.MaxPrice, request.InStock,
                request.Page, request.PageSize)), cancellationToken);
            return Ok(new ProductPageResponse(
                result.Items.Select(item => new ProductResponse(item.Id, item.Name, item.Stock,
                    item.Price, item.CreatedDate, item.UpdatedDate)).ToArray(),
                (int)Math.Min(result.TotalCount, int.MaxValue), result.Page, result.PageSize));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Elasticsearch ürün araması başarısız.");
            return StatusCode(503, "Ürün araması şu anda kullanılamıyor.");
        }
    }

    /// <summary>Guid kimliğiyle ürünü getirir.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductResponse>> GetProduct(Guid id, CancellationToken cancellationToken)
    {
        var product = await mediator.Send(new GetProductQuery(id), cancellationToken);
        return product is null ? NotFound() : Ok(ToResponse(product));
    }
    /// <summary>Yeni bir ürün oluşturur.</summary>
    [RolePermissionFilter(Permissions.ProductRead)]
    [HttpGet("manage/paged")]
    public Task<ActionResult<ProductPageResponse>> ReadProductsPage([FromQuery] ProductPageRequest request, CancellationToken ct) =>
        GetProductsPage(request, ct);

    [RolePermissionFilter(Permissions.ProductCreate)]
    [HttpPost]
    [TypeFilter(typeof(ValidationFilter<ProductRequest>))]
    public async Task<ActionResult<ProductResponse>> CreateProduct(
        ProductRequest request, CancellationToken cancellationToken)
    {
        var product = await mediator.Send(new CreateProductCommand(new Product
        {
            Name = request.Name,
            Stock = request.Stock,
            Price = request.Price
        }), cancellationToken);
        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, ToResponse(product));
    }

    /// <summary>Mevcut ürünün alanlarını günceller.</summary>
    [RolePermissionFilter(Permissions.ProductUpdate)]
    [HttpPut("{id:guid}")]
    [TypeFilter(typeof(ValidationFilter<ProductRequest>))]
    public async Task<ActionResult<ProductResponse>> UpdateProduct(
        Guid id, ProductRequest request, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Ürün kimliği boş Guid olamaz.");
        }

        var product = await mediator.Send(new UpdateProductCommand(id, new Product
        {
            Name = request.Name,
            Stock = request.Stock,
            Price = request.Price
        }), cancellationToken);
        return product is null ? NotFound() : Ok(ToResponse(product));
    }

    /// <summary>Guid kimliğiyle ürünü siler.</summary>
    [RolePermissionFilter(Permissions.ProductDelete)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteProduct(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Ürün kimliği boş Guid olamaz.");
        }

        if (!await mediator.Send(new DeleteProductCommand(id), cancellationToken))
        {
            return NotFound();
        }

        return NoContent();
    }

    private static ProductResponse ToResponse(Product product) =>
        new(product.Id, product.Name, product.Stock, product.Price,
            product.CreatedDate, product.UpdatedDate);

}
