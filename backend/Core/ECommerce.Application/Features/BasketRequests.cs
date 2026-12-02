using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Messaging;

namespace ECommerce.Application.Features;

public sealed record GetBasketQuery(Guid UserId) : IQuery<BasketView>;
public sealed record AddBasketItemCommand(Guid UserId, Guid ProductId, int Quantity) : ICommand<BasketView>;
public sealed record UpdateBasketItemCommand(Guid UserId, Guid ItemId, int Quantity) : ICommand<BasketView>;
public sealed record RemoveBasketItemCommand(Guid UserId, Guid ItemId) : ICommand<BasketView>;
public sealed record CheckoutBasketCommand(Guid UserId, string CustomerName, Guid BasketId, string Address,
    string? Note, decimal ExpectedTotal) : ICommand<CheckoutReceipt>;

public sealed class BasketHandlers(IBasketService baskets, IShoppingChangePublisher events,
    IProductSideEffects productEffects, IProductChangePublisher products)
    : IRequestHandler<GetBasketQuery, BasketView>,
      IRequestHandler<AddBasketItemCommand, BasketView>,
      IRequestHandler<UpdateBasketItemCommand, BasketView>,
      IRequestHandler<RemoveBasketItemCommand, BasketView>,
      IRequestHandler<CheckoutBasketCommand, CheckoutReceipt>
{
    public Task<BasketView> Handle(GetBasketQuery request, CancellationToken ct) =>
        baskets.GetAsync(request.UserId, ct);

    public async Task<BasketView> Handle(AddBasketItemCommand request, CancellationToken ct)
    {
        var basket = await baskets.AddAsync(request.UserId, request.ProductId, request.Quantity, ct);
        await events.BasketChangedAsync(request.UserId);
        return basket;
    }

    public async Task<BasketView> Handle(UpdateBasketItemCommand request, CancellationToken ct)
    {
        var basket = await baskets.UpdateItemAsync(request.UserId, request.ItemId, request.Quantity, ct);
        await events.BasketChangedAsync(request.UserId);
        return basket;
    }

    public async Task<BasketView> Handle(RemoveBasketItemCommand request, CancellationToken ct)
    {
        var basket = await baskets.RemoveItemAsync(request.UserId, request.ItemId, ct);
        await events.BasketChangedAsync(request.UserId);
        return basket;
    }

    public async Task<CheckoutReceipt> Handle(CheckoutBasketCommand request, CancellationToken ct)
    {
        var result = await baskets.CheckoutAsync(request.UserId, request.CustomerName, request.BasketId,
            request.Address, request.Note, request.ExpectedTotal, ct);
        if (!result.Created) return result.Receipt;

        await events.BasketChangedAsync(request.UserId);
        await events.OrderChangedAsync(result.Receipt.OrderId);
        await Task.WhenAll(result.Products.Select(async product =>
        {
            // Önce arama indeksini güncelle. Mağaza filtreli listeyi olaydan sonra yeniden okur.
            await productEffects.SavedAsync(product, CancellationToken.None);
            await products.PublishAsync(product.Id, ProductChange.Updated);
        }));
        return result.Receipt;
    }
}
