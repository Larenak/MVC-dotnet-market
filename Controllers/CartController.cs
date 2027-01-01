using Market.Data;
using Market.Models;
using Market.Services;
using Market.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Market.Controllers;

/// <summary>Постоянная корзина и оформление только для покупателя.</summary>
[Authorize(Roles = nameof(Buyer))]
public sealed class CartController(MarketDbContext db, OrderService orders) : MarketController
{
    /// <summary>Показывает текущие цены и доступное количество.</summary>
    public async Task<IActionResult> Index() => View(await orders.CartAsync(UserId));

    /// <summary>Добавляет единицу товара или меняет абсолютное количество.</summary>
    [HttpPost]
    public async Task<IActionResult> Change(int id, int? quantity, string? returnUrl)
    {
        var row = await db.Cart.FindAsync(UserId, id);
        var target = quantity ?? (row?.Quantity ?? 0) + 1;
        var available = await db.Stocks.Where(stock => stock.ProductId == id).SumAsync(stock => stock.Quantity);
        if (!ModelState.IsValid || target < 0 || target > Math.Min(999, available))
        {
            Warn($"Проверьте количество. Доступно для заказа до {Math.Min(999, available)} шт.");
        }
        else if (target == 0 && row is not null)
        {
            db.Cart.Remove(row);
        }
        else if (target > 0 && row is null)
        {
            db.Cart.Add(new CartItem { ProductId = id, BuyerId = UserId, Quantity = target });
        }
        else if (row is not null)
        {
            row.Quantity = target;
        }

        await db.SaveChangesAsync();
        return returnUrl is null ? RedirectToAction(nameof(Index)) : ReturnTo(returnUrl);
    }

    /// <summary>Формирует снимок корзины перед подтверждением.</summary>
    public async Task<IActionResult> Checkout()
    {
        var cart = await orders.CartAsync(UserId);
        return cart.Count == 0 ? RedirectToAction(nameof(Index))
            : View(new Checkout(cart, new DeliveryForm { Quote = Store.Quote(cart) }, orders.Arrival));
    }

    /// <summary>Создаёт заказ и переходит к отслеживанию.</summary>
    [HttpPost]
    public async Task<IActionResult> Checkout(DeliveryForm form)
    {
        var cart = await orders.CartAsync(UserId);
        if (!ModelState.IsValid || !Store.Valid(form))
        {
            ModelState.AddModelError("", "Проверьте адрес, способ оплаты и комментарий.");
            return View(new Checkout(cart, form, orders.Arrival));
        }

        var order = await orders.PlaceAsync(UserId, cart, form);
        if (order is null)
        {
            Warn("Цена, состав корзины или остаток изменились. Проверьте заказ ещё раз.");
            return RedirectToAction(nameof(Index));
        }

        return RedirectToAction("Details", "Orders", new { order.Id });
    }
}
