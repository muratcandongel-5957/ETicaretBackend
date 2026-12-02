using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record UpdateCustomerCommand(Guid Id, Customer Changes) : ICommand<Customer?>;
public sealed class UpdateCustomerCommandHandler(ICommerceWriteService service) : IRequestHandler<UpdateCustomerCommand, Customer?>
{
    public Task<Customer?> Handle(UpdateCustomerCommand r, CancellationToken cancellationToken) =>
        service.UpdateCustomerAsync(r.Id, r.Changes, cancellationToken);
}
