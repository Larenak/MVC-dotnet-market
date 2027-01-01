namespace Market.Models;

/// <summary>Общие реквизиты независимых учётных записей.</summary>
public abstract class Account
{
    /// <summary>Идентификатор записи.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Почта в нижнем регистре, уникальная внутри роли.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Имя человека или магазина.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Контактный телефон.</summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>Хеш пароля в формате ASP.NET Core Identity.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>Время регистрации UTC.</summary>
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    /// <summary>Метка для отзыва сеансов при изменении пароля.</summary>
    public Guid Stamp { get; set; } = Guid.NewGuid();
}

/// <summary>Покупатель, которому принадлежат корзина и заказы.</summary>
public sealed class Buyer : Account;

/// <summary>Продавец, размещающий собственные товары.</summary>
public sealed class Seller : Account
{
    /// <summary>Публичное название магазина с учётом ранее загруженных каталогов.</summary>
    public string DisplayName =>
        Email == "shop@example.test" && Name is "NiceWay • Демо" or "Лавка • Демо"
            ? "NiceWay"
            : Name;
}
