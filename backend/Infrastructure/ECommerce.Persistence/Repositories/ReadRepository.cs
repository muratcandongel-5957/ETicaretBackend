using System.Linq.Expressions;
using ECommerce.Application.Repositories;
using ECommerce.Domain.Entities.Common;
using ECommerce.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Persistence.Repositories;

/// <summary>
/// Eğitmenin generic repository desenindeki ortak EF Core okuma uygulaması.
/// Aynı sorgu ve tracking davranışı bütün BaseEntity türlerinde kullanılır.
/// </summary>
public class ReadRepository<T>(ECommerceDbContext dbContext) : IReadRepository<T> where T : BaseEntity
{
    public IQueryable<T> Table => dbContext.Set<T>();

    public IQueryable<T> GetAll(bool tracking = true) =>
        tracking ? Table : Table.AsNoTracking();

    public IQueryable<T> GetWhere(Expression<Func<T, bool>> predicate, bool tracking = true) =>
        GetAll(tracking).Where(predicate);

    public Task<T?> GetSingleAsync(Expression<Func<T, bool>> predicate, bool tracking = true,
        CancellationToken cancellationToken = default) =>
        GetWhere(predicate, tracking).FirstOrDefaultAsync(cancellationToken);

    public Task<T?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        FindAsync(id, tracking: true, cancellationToken: cancellationToken);

    public Task<T?> FindAsync(Guid id, bool tracking, CancellationToken cancellationToken = default) =>
        tracking
            ? dbContext.Set<T>().FindAsync([id], cancellationToken).AsTask()
            : GetSingleAsync(entity => entity.Id == id, tracking: false, cancellationToken: cancellationToken);

    public Task<T?> GetByIdAsync(Guid id, bool tracking = true,
        CancellationToken cancellationToken = default) =>
        GetSingleAsync(entity => entity.Id == id, tracking, cancellationToken);
}
