using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record DeleteProductCommand(Guid Id) : ICommand<bool>;
public sealed class DeleteProductCommandHandler(IProductService service, IProductSideEffects effects,
    IProductChangePublisher publisher) : IRequestHandler<DeleteProductCommand, bool>
{
    public async Task<bool> Handle(DeleteProductCommand r, CancellationToken cancellationToken)
    {
        if (!await service.DeleteProductAsync(r.Id, cancellationToken)) return false;
        await effects.DeletedAsync(r.Id, cancellationToken);
        await publisher.PublishAsync(r.Id, ProductChange.Deleted);
        return true;
    }
}
