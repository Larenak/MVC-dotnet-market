using Market.Data;
using Microsoft.EntityFrameworkCore;

namespace Market.Services;

/// <summary>Загружает один снимок количества товаров для карточек и общего меню в рамках запроса.</summary>
public sealed class CartSummary(MarketDbContext db)
{
    private Dictionary<int, int>? _quantities;

    /// <summary>Возвращает количества по артикулам без загрузки фотографий и связей.</summary>
    public async Task<IReadOnlyDictionary<int, int>> GetAsync(Guid buyerId) =>
        _quantities ??= await db.Cart.AsNoTracking().Where(item => item.BuyerId == buyerId)
            .ToDictionaryAsync(item => item.ProductId, item => item.Quantity);
}
