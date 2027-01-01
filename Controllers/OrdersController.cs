using Market.Data;
using Market.Models;
using Market.Services;
using Market.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Market.Controllers;

/// <summary>Состав, получение и история заказов покупателя.</summary>
[Authorize(Roles = nameof(Buyer))]
public sealed class OrdersController(MarketDbContext db, OrderService service) : MarketController
{
    /// <summary>Показывает новые заказы первыми.</summary>
    public async Task<IActionResult> Index() => View(await db.Orders.AsNoTracking()
        .Where(order => order.BuyerId == UserId).OrderByDescending(order => order.CreatedAt).ToListAsync());

    /// <summary>Загружает один собственный заказ.</summary>
    public async Task<IActionResult> Details(int id)
    {
        var order = await service.FindAsync(UserId, id);
        if (order is null)
        {
            return NotFound();
        }

        var ids = order.Lines.Select(line => line.ProductId).ToArray();
        var products = order.CanEdit
            ? await db.Products.Where(item => !ids.Contains(item.Id) && item.Stocks.Any(stock => stock.Quantity > 0))
                .OrderBy(item => item.Name).Cards().ToListAsync()
            : [];
        var form = new DeliveryForm { Pickup = order.Pickup, Payment = order.Payment, Comment = order.Comment };
        return View(new OrderDetails(order, products, form));
    }

    /// <summary>Правит данные получения до передачи в доставку.</summary>
    [HttpPost]
    public async Task<IActionResult> Edit(int id, DeliveryForm form)
    {
        var order = await service.FindAsync(UserId, id);
        if (order is null)
        {
            return NotFound();
        }

        if (!order.CanEdit || !ModelState.IsValid || !Store.Valid(form))
        {
            Warn("Заказ уже отправлен или данные получения некорректны.");
        }
        else
        {
            OrderService.SetDelivery(order, form);
            await db.SaveChangesAsync();
            TempData["Notice"] = "Данные получения сохранены.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Правит количество с одновременным обновлением складских резервов.</summary>
    [HttpPost]
    public async Task<IActionResult> Line(int id, int productId, int? quantity, bool add = false)
    {
        var order = await service.FindAsync(UserId, id);
        if (order is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid || quantity is null || !await service.ChangeAsync(order, productId, quantity.Value, add))
        {
            Warn("Позиция не изменена. Проверьте остаток, количество и статус заказа.");
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Отменяет неотправленный заказ с возвратом всех резервов.</summary>
    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var order = await service.FindAsync(UserId, id);
        if (order is null || !order.CanEdit)
        {
            return NotFound();
        }

        order.Lines.ForEach(StockService.Release);
        order.FinalStatus = "Отменён";
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Фиксирует получение только после прибытия в ПВЗ.</summary>
    [HttpPost]
    public async Task<IActionResult> Receive(int id)
    {
        var order = await service.FindAsync(UserId, id);
        if (order is null || order.Status != "Можно забирать")
        {
            return NotFound();
        }

        order.FinalStatus = "Получен";
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Удаляет завершённый заказ вместе с его позициями.</summary>
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == id && item.BuyerId == UserId);
        if (order?.FinalStatus is null)
        {
            return NotFound();
        }

        db.Orders.Remove(order);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
