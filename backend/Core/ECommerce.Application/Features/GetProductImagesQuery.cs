using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record GetProductImagesQuery(Guid ProductId) : IQuery<IReadOnlyList<ProductImageRecord>>;
public sealed class GetProductImagesQueryHandler(IProductImageService service) : IRequestHandler<GetProductImagesQuery, IReadOnlyList<ProductImageRecord>>
{
    public Task<IReadOnlyList<ProductImageRecord>> Handle(GetProductImagesQuery r, CancellationToken cancellationToken) =>
        service.ListAsync(r.ProductId, cancellationToken);
}
