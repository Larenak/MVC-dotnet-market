using System.ComponentModel.DataAnnotations;
using Market.Models;

namespace Market.ViewModels;

/// <summary>Параметры выдачи, сохраняемые в адресной строке.</summary>
public sealed class SearchFilter
{
    /// <summary>Поисковый запрос.</summary>
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Укажите от 1 до 100 символов.")]
    public string? Q { get; set; }

    /// <summary>Раздел.</summary>
    public string? Category { get; set; }

    /// <summary>Нижняя цена.</summary>
    [Range(0, 99999999, ErrorMessage = "Допустимый диапазон от 0 до 99999999.")]
    public decimal? Min { get; set; }

    /// <summary>Верхняя цена.</summary>
    [Range(0, 99999999, ErrorMessage = "Допустимый диапазон от 0 до 99999999.")]
    public decimal? Max { get; set; }

    /// <summary>Только в наличии.</summary>
    public bool Available { get; set; }

    /// <summary>Избранное в браузере.</summary>
    public bool Saved { get; set; }

    /// <summary>Порядок сортировки.</summary>
    public string? Sort { get; set; }

    /// <summary>Номер страницы.</summary>
    [Range(1, 1000000, ErrorMessage = "Допустимый диапазон от 1 до 1000000.")]
    public int Page { get; set; } = 1;
}

/// <summary>Ссылка на фотографию без загрузки двоичных данных вместе со списком.</summary>
public record Picture(int Id, int? Tile, string Name);

/// <summary>Краткая карточка товара.</summary>
public sealed record Card(int Id, int? Tile, string Name, decimal Price, int Quantity) : Picture(Id, Tile, Name);

/// <summary>Страница каталога и применённые фильтры.</summary>
public sealed record Catalog(SearchFilter Filter, List<Card> Items, int Pages, HashSet<int> Favorites);

/// <summary>Оформление с контрольным составом и ожидаемым временем выдачи.</summary>
public sealed record Checkout(List<CartItem> Items, DeliveryForm Form, DateTime Arrival);

/// <summary>Заказ и варианты новых позиций.</summary>
public sealed record OrderDetails(Order Order, List<Card> Products, DeliveryForm Form);
