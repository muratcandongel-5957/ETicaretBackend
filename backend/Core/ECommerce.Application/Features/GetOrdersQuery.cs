using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record GetOrdersQuery() : IQuery<IReadOnlyList<Order>>;
public sealed class GetOrdersQueryHandler(ICommerceReadService service) : IRequestHandler<GetOrdersQuery, IReadOnlyList<Order>>
{
    public Task<IReadOnlyList<Order>> Handle(GetOrdersQuery r, CancellationToken cancellationToken) =>
        service.GetOrdersAsync(cancellationToken);
}
