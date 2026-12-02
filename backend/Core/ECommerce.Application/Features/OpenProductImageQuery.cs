using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record OpenProductImageQuery(Guid ProductId, string FileName) : IQuery<StorageReadResult?>;
public sealed class OpenProductImageQueryHandler(IProductImageService service) : IRequestHandler<OpenProductImageQuery, StorageReadResult?>
{
    public Task<StorageReadResult?> Handle(OpenProductImageQuery r, CancellationToken cancellationToken) =>
        service.OpenReadAsync(r.ProductId, r.FileName, cancellationToken);
}
