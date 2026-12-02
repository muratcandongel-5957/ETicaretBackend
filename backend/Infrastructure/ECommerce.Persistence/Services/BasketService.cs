using ECommerce.Application.Abstractions.Services;
using ECommerce.Domain.Entities;
using ECommerce.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ECommerce.Persistence.Services;

public sealed class BasketService(ECommerceDbContext db) : IBasketService
{
    public async Task<BasketView> GetAsync(Guid userId, CancellationToken ct)
    {
        var basket = await db.Baskets.AsNoTracking().Include(b => b.Items).ThenInclude(i => i.Product)
            .SingleOrDefaultAsync(b => b.UserId == userId && b.CheckedOutAt == null, ct);

        if (basket is null) return new(null, []);

        var items = basket.Items.OrderBy(item => item.CreatedDate).ThenBy(item => item.Id)
            .Select(item => new BasketItemView(item.Id, item.ProductId, item.Product.Name,
                item.Product.Price, item.Quantity, item.Product.Stock)).ToArray();
        return new(basket.Id, items);
    }

    public async Task<BasketView> AddAsync(Guid userId, Guid productId, int quantity, CancellationToken ct)
    {
        await using var transaction = await LockBasketAsync(userId, ct);
        var basket = await GetActiveBasketAsync(userId, ct);
        var product = (await LockProductsAsync([productId], ct)).SingleOrDefault()
            ?? throw new BasketException(BasketError.NotFound, "Ürün bulunamadı.");
        if (basket is null)
        {
            basket = new Basket { Id = Guid.NewGuid(), UserId = userId };
            db.Baskets.Add(basket);
        }

        var existing = basket.Items.SingleOrDefault(item => item.ProductId == productId);
        var newQuantity = (long)(existing?.Quantity ?? 0) + quantity;
        EnsureStock(product, newQuantity);
        if (existing is null)
        {
            basket.Items.Add(new BasketItem {
                Id = Guid.NewGuid(), BasketId = basket.Id, ProductId = productId, Quantity = quantity
            });
        }
        else
        {
            existing.Quantity = (int)newQuantity;
        }
        return await SaveBasketAsync(userId, transaction, ct);
    }

    public async Task<BasketView> UpdateItemAsync(Guid userId, Guid itemId, int quantity, CancellationToken ct)
    {
        await using var transaction = await LockBasketAsync(userId, ct);
        var item = await GetActiveItemAsync(userId, itemId, ct);
        var product = (await LockProductsAsync([item.ProductId], ct)).SingleOrDefault()
            ?? throw new BasketException(BasketError.NotFound, "Ürün bulunamadı.");
        EnsureStock(product, quantity);
        item.Quantity = quantity;
        return await SaveBasketAsync(userId, transaction, ct);
    }

    public async Task<BasketView> RemoveItemAsync(Guid userId, Guid itemId, CancellationToken ct)
    {
        await using var transaction = await LockBasketAsync(userId, ct);
        var item = await GetActiveItemAsync(userId, itemId, ct);
        db.BasketItems.Remove(item);
        return await SaveBasketAsync(userId, transaction, ct);
    }

    public async Task<CheckoutResult> CheckoutAsync(Guid userId, string customerName, Guid basketId,
        string address, string? note, decimal expectedTotal, CancellationToken ct)
    {
        await using var transaction = await LockBasketAsync(userId, ct);
        var basket = await db.Baskets.Include(b => b.Items)
            .SingleOrDefaultAsync(b => b.Id == basketId && b.UserId == userId, ct)
            ?? throw new BasketException(BasketError.NotFound, "Sepet bulunamadı.");
        if (basket.CheckedOutAt is not null)
        {
            var previous = await db.Orders.AsNoTracking().Include(o => o.Lines)
                .SingleOrDefaultAsync(order => order.BasketId == basketId, ct)
                ?? throw new BasketException(BasketError.Conflict, "Bu sepet daha önce tamamlandı.");
            return new(ToReceipt(previous), false, []);
        }
        if (basket.Items.Count == 0)
            throw new BasketException(BasketError.Conflict, "Sepetiniz boş.");

        var products = await LockProductsAsync(basket.Items.Select(item => item.ProductId).ToArray(), ct);
        var productById = products.ToDictionary(product => product.Id);
        var order = new Order {
            Id = Guid.NewGuid(), BasketId = basket.Id, Address = address,
            Description = string.IsNullOrWhiteSpace(note) ? "Mağaza siparişi" : note
        };
        foreach (var item in basket.Items)
        {
            if (!productById.TryGetValue(item.ProductId, out var product))
                throw new BasketException(BasketError.Conflict, "Sepetteki ürünlerden biri artık satılmıyor.");
            EnsureStock(product, item.Quantity);
            product.Stock -= item.Quantity;
            order.Lines.Add(new OrderLine {
                OrderId = order.Id, ProductId = product.Id, ProductName = product.Name,
                UnitPrice = product.Price, Quantity = item.Quantity
            });
        }
        var receipt = ToReceipt(order);
        if (receipt.Total != expectedTotal)
            throw new BasketException(BasketError.Conflict, "Sepet toplamı değişti. Güncel tutarı kontrol edin.");

        order.Customer = await db.Customers.SingleOrDefaultAsync(c => c.UserId == userId, ct)
            ?? new Customer { Id = Guid.NewGuid(), UserId = userId, Name = customerName };
        basket.CheckedOutAt = DateTime.UtcNow;
        db.Orders.Add(order);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(receipt, true, products);
    }

    private Task<Basket?> GetActiveBasketAsync(Guid userId, CancellationToken ct) =>
        db.Baskets.Include(b => b.Items).SingleOrDefaultAsync(b => b.UserId == userId && b.CheckedOutAt == null, ct);

    private async Task<BasketItem> GetActiveItemAsync(Guid userId, Guid itemId, CancellationToken ct) =>
        (await GetActiveBasketAsync(userId, ct))?.Items.SingleOrDefault(item => item.Id == itemId)
        ?? throw new BasketException(BasketError.NotFound, "Sepet kalemi bulunamadı.");

    private async Task<IDbContextTransaction> LockBasketAsync(Guid userId, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            // Aynı hesaba ait sepet yazımlarını ve tekrar gönderilen checkout isteklerini sıralar.
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(42001, {userId.GetHashCode()})", ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    private Task<List<Product>> LockProductsAsync(Guid[] ids, CancellationToken ct) =>
        db.Products.FromSqlInterpolated($"SELECT * FROM products WHERE id = ANY({ids}) ORDER BY id FOR UPDATE")
            .ToListAsync(ct);

    private async Task<BasketView> SaveBasketAsync(Guid userId, IDbContextTransaction transaction, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BasketException(BasketError.Conflict, "Sepet değişti. Güncel sepeti kontrol edin.");
        }
        var view = await GetAsync(userId, ct);
        await transaction.CommitAsync(ct);
        return view;
    }

    private static void EnsureStock(Product product, long quantity)
    {
        if (quantity < 1 || quantity > product.Stock)
            throw new BasketException(BasketError.Conflict, $"{product.Name} için stok yetersiz. Mevcut stok: {product.Stock}.");
    }

    private static CheckoutReceipt ToReceipt(Order order) =>
        new(order.Id, order.Lines.Sum(line => (decimal)line.Quantity * line.UnitPrice));
}
