using System.ComponentModel.DataAnnotations;
using Market.Models;

namespace Market.ViewModels;

/// <summary>Только разрешённые к изменению поля товара.</summary>
public sealed class ProductForm
{
    /// <summary>Наименование.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Укажите от 2 до 150 символов.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Название раздела.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    public string Category { get; set; } = string.Empty;

    /// <summary>Описание.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    [StringLength(3000, MinimumLength = 3, ErrorMessage = "Укажите от 3 до 3000 символов.")]
    public string Description { get; set; } = string.Empty;

    /// <summary>Стоимость.</summary>
    [Range(typeof(decimal), "0.01", "99999999", ErrorMessage = "Укажите цену от 0,01 до 99 999 999 ₽.")]
    public decimal Price { get; set; }

    /// <summary>Масса в граммах.</summary>
    [Range(1, 1000000, ErrorMessage = "Допустимый диапазон от 1 до 1000000.")]
    public int Weight { get; set; }

    /// <summary>Месяцы гарантии.</summary>
    [Range(0, 360, ErrorMessage = "Допустимый диапазон от 0 до 360.")]
    public int Warranty { get; set; }

    /// <summary>Страна.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Укажите от 2 до 80 символов.")]
    public string Country { get; set; } = string.Empty;

    /// <summary>Новая фотография.</summary>
    public IFormFile? Photo { get; set; }

    /// <summary>Первый склад.</summary>
    [StringLength(180, MinimumLength = 3, ErrorMessage = "Укажите от 3 до 180 символов.")]
    public string? Address { get; set; }

    /// <summary>Начальное наличие.</summary>
    [Range(0, 1000000, ErrorMessage = "Допустимый диапазон от 0 до 1000000.")]
    public int Quantity { get; set; }

    /// <summary>Исходная версия строки.</summary>
    public uint Version { get; set; }
}

/// <summary>Поля складского остатка.</summary>
public sealed class StockForm
{
    /// <summary>Адрес.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    [StringLength(180, MinimumLength = 3, ErrorMessage = "Укажите от 3 до 180 символов.")]
    public string Address { get; set; } = string.Empty;

    /// <summary>Свободные единицы.</summary>
    [Range(0, 1000000, ErrorMessage = "Допустимый диапазон от 0 до 1000000.")]
    public int Quantity { get; set; }

    /// <summary>Исходная версия строки.</summary>
    public uint Version { get; set; }
}

/// <summary>Параметры получения заказа.</summary>
public sealed class DeliveryForm
{
    /// <summary>Пункт выдачи.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    public string Pickup { get; set; } = string.Empty;

    /// <summary>Вариант оплаты.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    public string Payment { get; set; } = string.Empty;

    /// <summary>Комментарий.</summary>
    [StringLength(500, MinimumLength = 1, ErrorMessage = "Укажите от 1 до 500 символов.")]
    public string? Comment { get; set; }

    /// <summary>Контрольная сумма состава корзины на экране оформления.</summary>
    public string? Quote { get; set; }
}
