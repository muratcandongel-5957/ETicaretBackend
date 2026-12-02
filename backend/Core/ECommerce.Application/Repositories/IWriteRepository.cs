using ECommerce.Domain.Entities.Common;

namespace ECommerce.Application.Repositories;

/// <summary>Her varlık için aynı ekleme, silme, güncelleme ve kaydetme işlemlerini tanımlar.</summary>
public interface IWriteRepository<T> : IRepository<T> where T : BaseEntity
{
    Task<bool> AddAsync(T entity, CancellationToken cancellationToken = default);

    Task<bool> AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default);

    bool Remove(T entity);

    bool RemoveRange(IEnumerable<T> entities);

    Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default);

    bool Update(T entity);

    /// <summary>Hazırlanan değişiklikleri tek veritabanı işlemiyle kaydeder.</summary>
    Task<int> SaveAsync(CancellationToken cancellationToken = default);
}
