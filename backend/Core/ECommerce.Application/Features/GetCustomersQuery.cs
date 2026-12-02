using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record GetCustomersQuery() : IQuery<IReadOnlyList<Customer>>;
public sealed class GetCustomersQueryHandler(ICommerceReadService service) : IRequestHandler<GetCustomersQuery, IReadOnlyList<Customer>>
{
    public Task<IReadOnlyList<Customer>> Handle(GetCustomersQuery r, CancellationToken cancellationToken) =>
        service.GetCustomersAsync(cancellationToken);
}
