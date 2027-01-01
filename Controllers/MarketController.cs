using Market.Services;
using Microsoft.AspNetCore.Mvc;

namespace Market.Controllers;

/// <summary>Общие операции перехода и сообщения после перенаправления.</summary>
public abstract class MarketController : Controller
{
    /// <summary>Код владельца текущего сеанса.</summary>
    protected Guid UserId => User.AccountId();

    /// <summary>Возвращает только на локальные страницы.</summary>
    protected IActionResult ReturnTo(string? path) =>
        Url.IsLocalUrl(path) ? LocalRedirect(path) : RedirectToAction("Index", "Home");

    /// <summary>Передаёт объяснение на следующую страницу.</summary>
    protected void Warn(string message) => TempData["Warning"] = message;
}
