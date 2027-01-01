using System.Globalization;
using Market.Models;
using Market.ViewModels;

namespace Market.Services;

/// <summary>Справочники и правила оформления в учебном магазине.</summary>
public static class Store
{
    /// <summary>Названия разделов и ключи пиктограмм.</summary>
    public static IReadOnlyDictionary<string, string> Categories { get; } = new Dictionary<string, string>
    {
        ["Электроника"] = "headphones",
        ["Одежда"] = "shirt",
        ["Обувь"] = "shoe",
        ["Дом"] = "lamp",
        ["Спорт"] = "sport",
        ["Красота"] = "beauty",
        ["Аксессуары"] = "bag",
        ["Детям"] = "bear"
    };

    /// <summary>Учебные адреса ПВЗ в Перми.</summary>
    public static IReadOnlyList<string> Points { get; } =
        ["Пермь, ул. Ленина, 50", "Пермь, ул. Мира, 41", "Пермь, ул. Букирева, 15"];

    /// <summary>Способы оплаты на месте.</summary>
    public static IReadOnlyList<string> Payments { get; } = ["Картой при получении", "Наличными при получении"];

    /// <summary>Стоимость доставки в ПВЗ в рублях.</summary>
    public const decimal Shipping = 0m;

    /// <summary>Формат суммы в рублях с копейками при необходимости.</summary>
    public static string Money(decimal amount) => amount.ToString("#,0.##", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";

    /// <summary>Представление времени для ПВЗ Перми.</summary>
    public static string Local(DateTime utc) => utc.AddHours(5).ToString("d MMMM yyyy, HH:mm");

    /// <summary>Проверяет выбор по серверному справочнику.</summary>
    public static bool Valid(DeliveryForm form) => Points.Contains(form.Pickup) && Payments.Contains(form.Payment);

    /// <summary>Вычисляет сумму только по текущим ценам из БД.</summary>
    public static decimal Subtotal(IEnumerable<CartItem> cart) => cart.Sum(row => row.Product.Price * row.Quantity);

    /// <summary>Сравниваемый снимок артикулов, цен и количества. Для расчёта оплаты не используется.</summary>
    public static string Quote(IEnumerable<CartItem> cart) =>
        string.Join(';', cart.OrderBy(row => row.ProductId)
            .Select(row => $"{row.ProductId}:{row.Product.Price}:{row.Quantity}"));

    /// <summary>Проекция без двоичных полей и без отдельных запросов для каждого остатка.</summary>
    public static IQueryable<Card> Cards(this IQueryable<Product> products) =>
        products.Select(item => new Card(item.Id, item.Tile, item.Name, item.Price, item.Stocks.Sum(stock => stock.Quantity)));
}
