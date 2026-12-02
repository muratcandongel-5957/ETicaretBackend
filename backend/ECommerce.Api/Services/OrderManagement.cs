using ECommerce.Api.Mail;
using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Messaging;
using ECommerce.Persistence.Contexts;
using ECommerce.Persistence.Identity;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Services;

public sealed record OrderSummary(Guid Id, string CustomerName, DateTime CreatedDate,
    DateTime? CompletedAt, int ItemCount, decimal? Total);
public sealed record OrderManagementPage(OrderSummary[] Items, int Total, int Page, int PageSize);
public sealed record GetOrderManagementPage(int Page, int PageSize, string? Search, bool? Completed)
    : IQuery<OrderManagementPage>;
public sealed record CompleteOrderCommand(Guid OrderId) : ICommand<CompletedOrder?>;
public sealed record CompletedOrder(Guid Id, DateTime CompletedAt);

public sealed class OrderManagement(ECommerceDbContext db, IdentityContext identity, MailQueue mail,
    IShoppingChangePublisher events) : IRequestHandler<GetOrderManagementPage, OrderManagementPage>,
    IRequestHandler<CompleteOrderCommand, CompletedOrder?>
{
    public async Task<OrderManagementPage> Handle(GetOrderManagementPage request, CancellationToken ct)
    {
        var query = db.Orders.AsNoTracking();
        if (request.Completed is bool completed)
            query = query.Where(order => order.CompletedAt.HasValue == completed);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().TrimStart('#').ToUpperInvariant();
            if (Guid.TryParse(term, out var orderId))
                query = query.Where(order => order.Id == orderId);
            else
            {
                var reference = term.ToLowerInvariant();
                query = query.Where(order => order.Customer.Name.ToUpper().Contains(term)
                    || order.Description.ToUpper().Contains(term) || order.Id.ToString().StartsWith(reference));
            }
        }
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(order => order.CreatedDate).ThenBy(order => order.Id)
            .Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)
            .Select(order => new OrderSummary(order.Id, order.Customer.Name, order.CreatedDate, order.CompletedAt,
                order.BasketId.HasValue ? order.Lines.Count : order.Products.Count,
                order.BasketId.HasValue ? order.Lines.Sum(line => (decimal)line.UnitPrice * line.Quantity) : null))
            .ToArrayAsync(ct);
        return new(rows, total, request.Page, request.PageSize);
    }

    public async Task<CompletedOrder?> Handle(CompleteOrderCommand request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var now = DateTime.UtcNow;
        var changed = await db.Orders.Where(order => order.Id == request.OrderId && order.CompletedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.CompletedAt, now)
                .SetProperty(order => order.UpdatedDate, now), ct);
        var order = await db.Orders.AsNoTracking().Where(order => order.Id == request.OrderId)
            .Select(order => new { order.Id, order.CompletedAt, order.Customer.UserId }).SingleOrDefaultAsync(ct);
        if (order?.CompletedAt is not DateTime completedAt) return null;

        if (changed == 1 && order.UserId is Guid userId)
        {
            var recipient = await identity.Users.Where(user => user.Id == userId)
                .Select(user => user.Email).SingleOrDefaultAsync(ct);
            if (!string.IsNullOrWhiteSpace(recipient))
                mail.Add(recipient, "ECommerce siparişiniz tamamlandı",
                    $"Siparişiniz tamamlandı.\nSipariş no: {order.Id:D}\nECommerce");
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        if (changed == 1) await events.OrderChangedAsync(order.Id);
        return new(order.Id, completedAt);
    }
}
