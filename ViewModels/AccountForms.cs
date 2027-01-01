using System.ComponentModel.DataAnnotations;
using Market.Models;

namespace Market.ViewModels;

/// <summary>Поля общего входа.</summary>
public class Credentials
{
    /// <summary>Выбор кабинета продавца.</summary>
    public bool AsSeller { get; set; }

    /// <summary>Электронная почта.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    [EmailAddress(ErrorMessage = "Проверьте почту.")]
    [StringLength(160, MinimumLength = 1, ErrorMessage = "Укажите от 1 до 160 символов.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Пароль.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Укажите от 8 до 100 символов.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

/// <summary>Данные регистрации.</summary>
public sealed class Registration : Credentials
{
    /// <summary>Имя или название магазина.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Укажите от 2 до 80 символов.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Контактный номер.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    [RegularExpression(ProfileForm.PhonePattern, ErrorMessage = "Укажите от 10 до 15 цифр, можно начать с +.")]
    public string Phone { get; set; } = string.Empty;
}

/// <summary>Изменяемые поля профиля.</summary>
public sealed class ProfileForm
{
    /// <summary>Имя.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Укажите от 2 до 80 символов.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Почта.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    [EmailAddress(ErrorMessage = "Проверьте почту.")]
    [StringLength(160, MinimumLength = 1, ErrorMessage = "Укажите от 1 до 160 символов.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Телефон.</summary>
    [Required(ErrorMessage = "Заполните поле.")]
    [RegularExpression(PhonePattern, ErrorMessage = "Укажите от 10 до 15 цифр, можно начать с +.")]
    public string Phone { get; set; } = string.Empty;

    /// <summary>Новый пароль.</summary>
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Укажите от 8 до 100 символов.")]
    [DataType(DataType.Password)]
    public string? NewPassword { get; set; }

    /// <summary>Подтверждение смены пароля.</summary>
    [DataType(DataType.Password)]
    public string? CurrentPassword { get; set; }

    /// <summary>Международный или национальный номер без разделителей.</summary>
    public const string PhonePattern = @"^\+?[0-9]{10,15}$";
}
