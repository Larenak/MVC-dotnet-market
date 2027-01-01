namespace Market.Models;

/// <summary>Карточка товара одного магазина.</summary>
public sealed class Product
{
    /// <summary>Артикул.</summary>
    public int Id { get; set; }

    /// <summary>Владелец.</summary>
    public Guid SellerId { get; set; }

    /// <summary>Магазин.</summary>
    public Seller Seller { get; set; } = null!;

    /// <summary>Наименование.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Раздел каталога.</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>Описание.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Текущая цена в рублях.</summary>
    public decimal Price { get; set; }

    /// <summary>Масса в граммах.</summary>
    public int Weight { get; set; }

    /// <summary>Гарантия в месяцах.</summary>
    public int Warranty { get; set; }

    /// <summary>Страна производства.</summary>
    public string Country { get; set; } = string.Empty;

    /// <summary>Пользовательская фотография.</summary>
    public byte[]? Photo { get; set; }

    /// <summary>Тип загруженного изображения.</summary>
    public string? PhotoType { get; set; }

    /// <summary>Номер иллюстрации в демонстрационной сетке.</summary>
    public int? Tile { get; set; }

    /// <summary>Доступные остатки.</summary>
    public List<Stock> Stocks { get; set; } = [];

    /// <summary>Версия строки PostgreSQL.</summary>
    public uint Version { get; set; }
}

/// <summary>Остаток конкретного товара на складе.</summary>
public sealed class Stock
{
    /// <summary>Код остатка.</summary>
    public int Id { get; set; }

    /// <summary>Код товара.</summary>
    public int ProductId { get; set; }

    /// <summary>Товар.</summary>
    public Product Product { get; set; } = null!;

    /// <summary>Адрес склада.</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>Свободные единицы.</summary>
    public int Quantity { get; set; }

    /// <summary>Версия для обнаружения параллельной продажи.</summary>
    public uint Version { get; set; }
}
