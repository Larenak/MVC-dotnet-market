namespace Market.Models;

/// <summary>Заказ с фиксированной стоимостью и временем выдачи.</summary>
public sealed class Order
{
    /// <summary>Номер заказа.</summary>
    public int Id { get; set; }

    /// <summary>Владелец.</summary>
    public Guid BuyerId { get; set; }

    /// <summary>Оформление по UTC.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Ожидаемая готовность по UTC.</summary>
    public DateTime Arrival { get; set; }

    /// <summary>Способ оплаты при получении.</summary>
    public string Payment { get; set; } = string.Empty;

    /// <summary>Адрес ПВЗ.</summary>
    public string Pickup { get; set; } = string.Empty;

    /// <summary>Пожелание клиента.</summary>
    public string? Comment { get; set; }

    /// <summary>Стоимость доставки.</summary>
    public decimal Shipping { get; set; }

    /// <summary>Сумма с учётом доставки.</summary>
    public decimal Total { get; set; }

    /// <summary>Явный статус после отмены или выдачи.</summary>
    public string? FinalStatus { get; set; }

    /// <summary>Зафиксированный состав заказа.</summary>
    public List<OrderLine> Lines { get; set; } = [];

    /// <summary>Версия заказа.</summary>
    public uint Version { get; set; }

    /// <summary>Отправка в середине срока.</summary>
    public DateTime Dispatch => CreatedAt + (Arrival - CreatedAt) / 2;

    /// <summary>Можно ли ещё менять состав.</summary>
    public bool CanEdit => FinalStatus is null && DateTime.UtcNow < Dispatch;

    /// <summary>Состояние с учётом текущего времени.</summary>
    public string Status => FinalStatus ?? GetStage(DateTime.UtcNow);

    private string GetStage(DateTime now)
    {
        if (now >= Arrival)
        {
            return "Можно забирать";
        }

        return now >= Dispatch ? "В пути" : "Собирается";
    }
}

/// <summary>Позиция с ценой на момент добавления.</summary>
public sealed class OrderLine
{
    /// <summary>Номер заказа.</summary>
    public int OrderId { get; set; }

    /// <summary>Заказ.</summary>
    public Order Order { get; set; } = null!;

    /// <summary>Артикул.</summary>
    public int ProductId { get; set; }

    /// <summary>Товар.</summary>
    public Product Product { get; set; } = null!;

    /// <summary>Заказанное количество.</summary>
    public int Quantity { get; set; }

    /// <summary>Цена за единицу.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Распределение по складам.</summary>
    public List<Allocation> Allocations { get; set; } = [];
}

/// <summary>Связь позиции с остатком, соответствующая свойствам товара на схеме.</summary>
public sealed class Allocation
{
    /// <summary>Номер заказа.</summary>
    public int OrderId { get; set; }

    /// <summary>Артикул.</summary>
    public int ProductId { get; set; }

    /// <summary>Позиция.</summary>
    public OrderLine Line { get; set; } = null!;

    /// <summary>Код остатка.</summary>
    public int StockId { get; set; }

    /// <summary>Склад отправки.</summary>
    public Stock Stock { get; set; } = null!;

    /// <summary>Зарезервированные единицы.</summary>
    public int Quantity { get; set; }
}
