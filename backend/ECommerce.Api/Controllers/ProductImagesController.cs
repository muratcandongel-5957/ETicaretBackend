using ECommerce.Application.Features;
using ECommerce.Application.Messaging;
using Microsoft.AspNetCore.Authorization;
using ECommerce.Api.Contracts;
using ECommerce.Api.Identity;
using ECommerce.Application.Abstractions.Services;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/products/images/{productId:guid}")]
public sealed class ProductImagesController(
    IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductImageResponse>>> GetImages(
        Guid productId, CancellationToken cancellationToken)
    {
        if (await mediator.Send(new GetProductQuery(productId), cancellationToken) is null)
        {
            return NotFound();
        }

        return Ok((await mediator.Send(new GetProductImagesQuery(productId), cancellationToken))
            .Select(file => ToResponse(productId, file)).ToArray());
    }

    [RolePermissionFilter(Permissions.ProductUpdate)]
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(26 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 26 * 1024 * 1024)]
    public async Task<ActionResult<IReadOnlyList<ProductImageResponse>>> Upload(
        Guid productId, [FromForm] List<IFormFile> files, CancellationToken cancellationToken)
    {
        if (await mediator.Send(new GetProductQuery(productId), cancellationToken) is null)
        {
            return NotFound();
        }

        try
        {
            var uploads = files.Select(file =>
                new UploadFile(file.FileName, file.Length, file.OpenReadStream)).ToArray();
            var uploaded = await mediator.Send(new UploadProductImagesCommand(productId, uploads), cancellationToken);
            return Ok(uploaded.Select(file => ToResponse(productId, file)).ToArray());
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpGet("{fileName}")]
    public async Task<IActionResult> GetImage(
        Guid productId, string fileName, CancellationToken cancellationToken)
    {
        if (await mediator.Send(new GetProductQuery(productId), cancellationToken) is null)
            return NotFound();

        var download = await mediator.Send(new OpenProductImageQuery(productId, fileName), cancellationToken);
        if (download is null)
        {
            return NotFound();
        }

        Response.Headers.XContentTypeOptions = "nosniff";
        return File(download.Content, download.File.ContentType);
    }

    private static ProductImageResponse ToResponse(Guid productId, ProductImageRecord file) =>
        new(file.FileName, $"/api/products/images/{productId:D}/{file.FileName}",
            file.SizeBytes, file.ContentType, file.Id, file.Path,
            file.FileType, file.CreatedDate);
}
