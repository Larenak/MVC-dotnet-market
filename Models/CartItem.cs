namespace Market.Models;

/// <summary>Выбранный товар без складского резерва.</summary>
public sealed class CartItem
{
    /// <summary>Владелец.</summary>
    public Guid BuyerId { get; set; }

    /// <summary>Артикул.</summary>
    public int ProductId { get; set; }

    /// <summary>Товар.</summary>
    public Product Product { get; set; } = null!;

    /// <summary>Количество для оформления.</summary>
    public int Quantity { get; set; }

    /// <summary>Версия для параллельных изменений.</summary>
    public uint Version { get; set; }
}
