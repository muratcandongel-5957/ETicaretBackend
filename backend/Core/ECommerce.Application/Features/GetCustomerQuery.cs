using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record GetCustomerQuery(Guid Id) : IQuery<Customer?>;
public sealed class GetCustomerQueryHandler(ICommerceReadService service) : IRequestHandler<GetCustomerQuery, Customer?>
{
    public Task<Customer?> Handle(GetCustomerQuery r, CancellationToken cancellationToken) =>
        service.GetCustomerAsync(r.Id, cancellationToken);
}
