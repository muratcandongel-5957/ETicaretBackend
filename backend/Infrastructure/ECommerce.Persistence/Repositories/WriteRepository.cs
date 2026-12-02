using ECommerce.Application.Repositories;
using ECommerce.Domain.Entities.Common;
using ECommerce.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Persistence.Repositories;

/// <summary>
/// Bütün BaseEntity türlerinde ekleme, silme ve güncellemeyi aynı EF Core koduyla yapar.
/// SaveAsync çağrılana kadar değişiklikler veritabanına gönderilmez.
/// </summary>
public class WriteRepository<T>(ECommerceDbContext dbContext) : IWriteRepository<T> where T : BaseEntity
{
    private DbSet<T> Set => dbContext.Set<T>();

    public IQueryable<T> Table => Set;

    public async Task<bool> AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        var entry = await Set.AddAsync(entity, cancellationToken);
        return entry.State == EntityState.Added;
    }

    public async Task<bool> AddRangeAsync(IEnumerable<T> entities,
        CancellationToken cancellationToken = default)
    {
        await Set.AddRangeAsync(entities, cancellationToken);
        return true;
    }

    public bool Remove(T entity) => Set.Remove(entity).State == EntityState.Deleted;

    public bool RemoveRange(IEnumerable<T> entities)
    {
        Set.RemoveRange(entities);
        return true;
    }

    public async Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await Set.FindAsync([id], cancellationToken);
        return entity is not null && Remove(entity);
    }

    public bool Update(T entity) => Set.Update(entity).State == EntityState.Modified;

    public Task<int> SaveAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
