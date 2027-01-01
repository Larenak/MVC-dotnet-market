using Market.Data;
using Market.Models;
using Market.Services;
using Market.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Market.Controllers;

/// <summary>Общедоступная витрина с серверной фильтрацией и постраничным выводом.</summary>
public sealed class HomeController(MarketDbContext db) : MarketController
{
    private const int PageSize = 20;
    private const string SavedCookie = "Lavka.Saved";

    /// <summary>Ищет товары, сохраняя фильтры в URL.</summary>
    public async Task<IActionResult> Index([FromQuery] SearchFilter filter)
    {
        var favorites = ReadFavorites();
        var query = db.Products.AsNoTracking();
        if (filter.Min > filter.Max)
        {
            ModelState.AddModelError("", "Минимальная цена больше максимальной.");
        }

        if (!ModelState.IsValid)
        {
            return View(new Catalog(filter, [], 0, favorites));
        }

        if (filter.Saved)
        {
            query = query.Where(item => favorites.Contains(item.Id));
        }

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var term = filter.Q.Trim().ToLowerInvariant();
            query = query.Where(item => item.Name.ToLower().Contains(term) || item.Description.ToLower().Contains(term));
        }

        if (!string.IsNullOrEmpty(filter.Category))
        {
            query = query.Where(item => item.Category == filter.Category);
        }

        if (filter.Min.HasValue)
        {
            query = query.Where(item => item.Price >= filter.Min);
        }

        if (filter.Max.HasValue)
        {
            query = query.Where(item => item.Price <= filter.Max);
        }

        if (filter.Available)
        {
            query = query.Where(item => item.Stocks.Any(stock => stock.Quantity > 0));
        }

        var count = await query.CountAsync();
        var sorted = filter.Sort switch
        {
            "asc" => query.OrderBy(item => item.Price).ThenBy(item => item.Id),
            "desc" => query.OrderByDescending(item => item.Price).ThenBy(item => item.Id),
            _ => query.OrderByDescending(item => item.Id)
        };
        var cards = await sorted.Skip((filter.Page - 1) * PageSize).Take(PageSize).Cards().ToListAsync();
        return View(new Catalog(filter, cards, (count + PageSize - 1) / PageSize, favorites));
    }

    /// <summary>Перечисляет все категории.</summary>
    public IActionResult Categories() => View();

    /// <summary>Открывает карточку с актуальными остатками.</summary>
    public async Task<IActionResult> Details(int id)
    {
        var product = await db.Products.AsNoTracking().Include(item => item.Seller)
            .Include(item => item.Stocks).SingleOrDefaultAsync(item => item.Id == id);
        ViewData["Favorite"] = ReadFavorites().Contains(id);
        return product is null ? NotFound() : View(product);
    }

    /// <summary>Отдаёт фотографию с проверенным типом содержимого.</summary>
    [ResponseCache(Duration = 60)]
    public async Task<IActionResult> Image(int id)
    {
        var photo = await db.Products.Where(item => item.Id == id)
            .Select(item => new { item.Photo, item.PhotoType }).SingleOrDefaultAsync();
        Response.Headers.XContentTypeOptions = "nosniff";
        return photo?.Photo is null ? Redirect("/images/blank.svg") : File(photo.Photo, photo.PhotoType!);
    }

    /// <summary>Обновляет локальный список избранного.</summary>
    [HttpPost]
    public IActionResult Favorite(int id, string? returnUrl)
    {
        var saved = ReadFavorites();
        if (!saved.Remove(id) && id > 0)
        {
            if (saved.Count >= 100)
            {
                Warn("В избранном уже 100 товаров. Уберите один, чтобы добавить новый.");
            }
            else
            {
                saved.Add(id);
            }
        }

        Response.Cookies.Append(SavedCookie, string.Join('-', saved),
            new CookieOptions { HttpOnly = true, MaxAge = TimeSpan.FromDays(365), SameSite = SameSiteMode.Lax });
        return ReturnTo(returnUrl);
    }

    /// <summary>Показывает номер запроса без конфиденциальных данных.</summary>
    [IgnoreAntiforgeryToken]
    public IActionResult Error() => View(new ErrorViewModel(HttpContext.TraceIdentifier));

    private HashSet<int> ReadFavorites() => (Request.Cookies[SavedCookie] ?? "").Split('-')
        .Take(100).Select(value => int.TryParse(value, out int id) ? id : 0).Where(id => id > 0).ToHashSet();
}
