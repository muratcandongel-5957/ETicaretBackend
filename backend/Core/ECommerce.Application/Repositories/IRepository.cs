using ECommerce.Domain.Entities.Common;

namespace ECommerce.Application.Repositories;

/// <summary>
/// Bütün varlık repository'leri için ortak sözleşme.
/// IQueryable, sorgunun veritabanında tamamlanmasına izin verir; EF Core tipi dışarı sızmaz.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    IQueryable<T> Table { get; }
}
