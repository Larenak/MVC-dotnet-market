using System.Security.Claims;
using Market.Data;
using Market.Models;
using Microsoft.EntityFrameworkCore;

namespace Market.Services;

/// <summary>Находит владельца сессии по идентификатору и роли в подписанном cookie.</summary>
public sealed class CurrentAccount(MarketDbContext db)
{
    /// <summary>Читает профиль с повторным использованием отслеживаемой записи.</summary>
    public async Task<Account?> FindAsync(ClaimsPrincipal user)
    {
        var id = user.AccountId();
        return user.IsInRole(nameof(Seller)) ? await db.Sellers.FindAsync(id) : await db.Buyers.FindAsync(id);
    }

    /// <summary>Ищет электронную почту только в выбранной роли.</summary>
    public async Task<Account?> ByEmailAsync(string email, bool seller)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return seller
            ? await db.Sellers.SingleOrDefaultAsync(item => item.Email == normalized)
            : await db.Buyers.SingleOrDefaultAsync(item => item.Email == normalized);
    }
}

/// <summary>Доступ к идентификатору текущего пользователя.</summary>
public static class PrincipalExtensions
{
    /// <summary>Возвращает идентификатор или пустое значение для гостя.</summary>
    public static Guid AccountId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out Guid id) ? id : Guid.Empty;
}
