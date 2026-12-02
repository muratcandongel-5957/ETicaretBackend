using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record UploadProductImagesCommand(Guid ProductId, IReadOnlyList<UploadFile> Uploads) : ICommand<IReadOnlyList<ProductImageRecord>>;
public sealed class UploadProductImagesCommandHandler(IProductImageService service) : IRequestHandler<UploadProductImagesCommand, IReadOnlyList<ProductImageRecord>>
{
    public Task<IReadOnlyList<ProductImageRecord>> Handle(UploadProductImagesCommand r, CancellationToken cancellationToken) =>
        service.UploadAsync(r.ProductId, r.Uploads, cancellationToken);
}
