using System.Linq.Expressions;
using ECommerce.Domain.Entities.Common;

namespace ECommerce.Application.Repositories;

/// <summary>Her varlık için aynı okuma işlemlerini tanımlar.</summary>
public interface IReadRepository<T> : IRepository<T> where T : BaseEntity
{
    /// <summary>Takip açıkken değişiklikler kaydedilebilir; salt okumada kapatılabilir.</summary>
    IQueryable<T> GetAll(bool tracking = true);

    /// <summary>Koşulu veritabanı sorgusuna ekler.</summary>
    IQueryable<T> GetWhere(Expression<Func<T, bool>> predicate, bool tracking = true);

    /// <summary>Koşula uyan ilk varlığı getirir.</summary>
    Task<T?> GetSingleAsync(Expression<Func<T, bool>> predicate, bool tracking = true,
        CancellationToken cancellationToken = default);

    /// <summary>Birincil anahtarla varlığı bulur; izlenen varlık varsa onu kullanır.</summary>
    Task<T?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Birincil anahtarla varlığı bulur; tracking kapalıysa varlığı izlemez.</summary>
    Task<T?> FindAsync(Guid id, bool tracking, CancellationToken cancellationToken = default);

    /// <summary>Guid kimliğiyle varlığı getirir.</summary>
    Task<T?> GetByIdAsync(Guid id, bool tracking = true, CancellationToken cancellationToken = default);
}
