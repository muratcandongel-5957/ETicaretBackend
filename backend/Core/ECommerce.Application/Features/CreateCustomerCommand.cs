using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record CreateCustomerCommand(Customer Customer) : ICommand<Customer>;
public sealed class CreateCustomerCommandHandler(ICommerceWriteService service) : IRequestHandler<CreateCustomerCommand, Customer>
{
    public Task<Customer> Handle(CreateCustomerCommand r, CancellationToken cancellationToken) =>
        service.CreateCustomerAsync(r.Customer, cancellationToken);
}
