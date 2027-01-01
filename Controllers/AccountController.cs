using System.Security.Claims;
using Market.Data;
using Market.Models;
using Market.Services;
using Market.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Market.Controllers;

/// <summary>Регистрация, вход и управление собственным профилем.</summary>
public sealed class AccountController(
    MarketDbContext db, CurrentAccount accounts, IPasswordHasher<Account> hasher) : MarketController
{
    /// <summary>Запрашивает пароль и роль.</summary>
    public IActionResult Login(string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new Credentials());
    }

    /// <summary>Проверяет пароль именно выбранного профиля.</summary>
    [HttpPost]
    public async Task<IActionResult> Login(Credentials form, string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var account = await accounts.ByEmailAsync(form.Email, form.AsSeller);
        if (account is null || !Matches(account, form.Password))
        {
            ModelState.AddModelError("", "Проверьте роль, почту и пароль.");
            return View(form);
        }

        return await EnterAsync(account, returnUrl);
    }

    /// <summary>Открывает форму нового профиля.</summary>
    public IActionResult Register(string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new Registration());
    }

    /// <summary>Создаёт независимую запись в выбранной роли.</summary>
    [HttpPost]
    public async Task<IActionResult> Register(Registration form, string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid || !await EmailFreeAsync(form.Email, form.AsSeller))
        {
            return View(form);
        }

        Account account = form.AsSeller ? new Seller() : new Buyer();
        account.Name = form.Name.Trim();
        account.Email = form.Email.Trim().ToLowerInvariant();
        account.Phone = form.Phone;
        account.PasswordHash = hasher.HashPassword(account, form.Password);
        db.Add(account);
        await db.SaveChangesAsync();
        return await EnterAsync(account, returnUrl);
    }

    /// <summary>Открывает данные текущей учётной записи.</summary>
    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var account = (await accounts.FindAsync(User))!;
        ViewData["Registered"] = account.RegisteredAt;
        return View(new ProfileForm { Name = account.Name, Email = account.Email, Phone = account.Phone });
    }

    /// <summary>Сохраняет контактные данные и при запросе меняет пароль.</summary>
    [HttpPost, Authorize]
    public async Task<IActionResult> Profile(ProfileForm form)
    {
        var account = (await accounts.FindAsync(User))!;
        ViewData["Registered"] = account.RegisteredAt;
        if (form.NewPassword is not null && !Matches(account, form.CurrentPassword))
        {
            ModelState.AddModelError(nameof(form.CurrentPassword), "Неверный текущий пароль.");
        }

        if (!ModelState.IsValid || !await EmailFreeAsync(form.Email, account is Seller, account.Id))
        {
            return View(form);
        }

        account.Name = form.Name.Trim();
        account.Email = form.Email.Trim().ToLowerInvariant();
        account.Phone = form.Phone;
        if (form.NewPassword is not null)
        {
            account.PasswordHash = hasher.HashPassword(account, form.NewPassword);
            account.Stamp = Guid.NewGuid();
        }

        await db.SaveChangesAsync();
        TempData["Notice"] = "Профиль обновлён.";
        return await EnterAsync(account, Url.Action(nameof(Profile)));
    }

    /// <summary>Удаляет профиль без зависимых заказов или товаров после проверки пароля.</summary>
    [HttpPost, Authorize]
    public async Task<IActionResult> Delete(string? password)
    {
        var account = (await accounts.FindAsync(User))!;
        if (!Matches(account, password))
        {
            Warn("Для удаления нужен правильный пароль.");
            return RedirectToAction(nameof(Profile));
        }

        var hasLinks = account is Seller
            ? await db.Products.AnyAsync(item => item.SellerId == UserId)
            : await db.Orders.AnyAsync(item => item.BuyerId == UserId);
        if (hasLinks)
        {
            Warn("Сначала удалите связанные товары или заказы.");
            return RedirectToAction(nameof(Profile));
        }

        db.Remove(account);
        await db.SaveChangesAsync();
        return await Logout();
    }

    /// <summary>Завершает текущий сеанс.</summary>
    [HttpPost, Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    /// <summary>Отказывает в доступе к кабинету другой роли.</summary>
    public IActionResult Denied()
    {
        Response.StatusCode = 403;
        return View();
    }

    private bool Matches(Account account, string? password) =>
        password is { Length: >= 8 and <= 100 } &&
        hasher.VerifyHashedPassword(account, account.PasswordHash, password) != PasswordVerificationResult.Failed;

    private async Task<bool> EmailFreeAsync(string email, bool seller, Guid? currentId = null)
    {
        var existing = await accounts.ByEmailAsync(email, seller);
        if (existing is null || existing.Id == currentId)
        {
            return true;
        }

        ModelState.AddModelError(nameof(Credentials.Email), "Эта почта уже занята в выбранной роли.");
        return false;
    }

    private async Task<IActionResult> EnterAsync(Account account, string? returnUrl)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new Claim(ClaimTypes.Role, account.GetType().Name),
            new Claim("stamp", account.Stamp.ToString())
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true });
        return account is Seller && returnUrl != Url.Action(nameof(Profile))
            ? RedirectToAction("Index", "Seller")
            : ReturnTo(returnUrl);
    }
}
