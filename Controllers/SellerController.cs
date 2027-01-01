using Market.Data;
using Market.Models;
using Market.Services;
using Market.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Market.Controllers;

/// <summary>Управление ассортиментом, складами и продажами только своего магазина.</summary>
[Authorize(Roles = nameof(Seller))]
public sealed class SellerController(MarketDbContext db) : MarketController
{
    private IQueryable<Product> OwnProducts => db.Products.Where(item => item.SellerId == UserId);

    /// <summary>Выводит собственные товары с суммарным остатком.</summary>
    public async Task<IActionResult> Index() =>
        View(await OwnProducts.OrderByDescending(item => item.Id).Cards().ToListAsync());

    /// <summary>Открывает форму нового или существующего товара.</summary>
    public async Task<IActionResult> Product(int id = 0)
    {
        if (id == 0)
        {
            return View(new ProductForm());
        }

        var item = await OwnProducts.SingleOrDefaultAsync(product => product.Id == id);
        return item is null ? NotFound() : View(new ProductForm
        {
            Name = item.Name,
            Description = item.Description,
            Category = item.Category,
            Country = item.Country,
            Weight = item.Weight,
            Warranty = item.Warranty,
            Price = item.Price,
            Version = item.Version
        });
    }

    /// <summary>Публикует товар с первым складом или сохраняет обновление.</summary>
    [HttpPost]
    public async Task<IActionResult> Product(int id, ProductForm form)
    {
        var item = id == 0 ? new Product { SellerId = UserId }
            : await OwnProducts.SingleOrDefaultAsync(product => product.Id == id);
        if (item is null)
        {
            return NotFound();
        }

        if (id == 0 && string.IsNullOrWhiteSpace(form.Address))
        {
            ModelState.AddModelError(nameof(form.Address), "Укажите адрес первого склада.");
        }

        if (!Store.Categories.ContainsKey(form.Category ?? ""))
        {
            ModelState.AddModelError(nameof(form.Category), "Выберите категорию.");
        }

        if (form.Price != decimal.Round(form.Price, 2))
        {
            ModelState.AddModelError(nameof(form.Price), "Укажите не более двух знаков после запятой.");
        }

        if (item.Version != form.Version)
        {
            return View("Conflict");
        }

        if (!ModelState.IsValid || !await ApplyPhotoAsync(item, form.Photo))
        {
            return View(form);
        }

        item.Name = form.Name.Trim();
        item.Description = form.Description.Trim();
        item.Country = form.Country.Trim();
        item.Category = form.Category!;
        item.Weight = form.Weight;
        item.Warranty = form.Warranty;
        item.Price = form.Price;
        if (id == 0)
        {
            item.Stocks.Add(new Stock { Address = form.Address!.Trim(), Quantity = form.Quantity });
            db.Products.Add(item);
        }

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Удаляет товар без зависимых позиций заказа.</summary>
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await OwnProducts.SingleOrDefaultAsync(product => product.Id == id);
        if (item is null)
        {
            return NotFound();
        }

        if (await db.Lines.AnyAsync(line => line.ProductId == id))
        {
            Warn("У товара есть заказы. Для приостановки продаж обнулите свободный остаток.");
        }
        else
        {
            db.Products.Remove(item);
            await db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Список адресов и остатков выбранного товара.</summary>
    public async Task<IActionResult> Stocks(int id)
    {
        var item = await OwnProducts.Include(product => product.Stocks).SingleOrDefaultAsync(product => product.Id == id);
        return item is null ? NotFound() : View(item);
    }

    /// <summary>Добавляет склад или правит свободный остаток на нём.</summary>
    [HttpPost]
    public async Task<IActionResult> Stock(int id, int stockId, StockForm form)
    {
        var item = await OwnProducts.Include(product => product.Stocks).SingleOrDefaultAsync(product => product.Id == id);
        if (item is null)
        {
            return NotFound();
        }

        var row = stockId == 0 ? new Stock() : item.Stocks.SingleOrDefault(stock => stock.Id == stockId);
        if (row is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid || item.Stocks.Any(stock => stock.Id != stockId &&
            string.Equals(stock.Address, form.Address.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            Warn("Укажите уникальный адрес от 3 до 180 символов и остаток от 0 до 1 000 000.");
        }
        else if (row.Version != form.Version)
        {
            Warn("Остаток изменился. Проверьте новое значение.");
        }
        else
        {
            row.Address = form.Address.Trim();
            row.Quantity = form.Quantity;
            if (stockId == 0)
            {
                item.Stocks.Add(row);
            }

            await db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Stocks), new { id });
    }

    /// <summary>Удаляет остаток, если он не связан с отгрузкой.</summary>
    [HttpPost]
    public async Task<IActionResult> DeleteStock(int id, int stockId)
    {
        var stock = await db.Stocks.SingleOrDefaultAsync(row =>
            row.Id == stockId && row.ProductId == id && row.Product.SellerId == UserId);
        if (stock is null)
        {
            return NotFound();
        }

        if (await db.Allocations.AnyAsync(row => row.StockId == stockId))
        {
            Warn("Склад связан с заказом. Удаление недоступно.");
        }
        else
        {
            db.Stocks.Remove(stock);
            await db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Stocks), new { id });
    }

    /// <summary>Выводит свои позиции заказов и их распределение.</summary>
    public async Task<IActionResult> Sales() =>
        View(await SalesQuery().AsNoTrackingWithIdentityResolution().OrderByDescending(line => line.OrderId).ToListAsync());

    /// <summary>Переносит часть или весь резерв на другой склад данного товара.</summary>
    [HttpPost]
    public async Task<IActionResult> Transfer(int orderId, int productId, int sourceId, int destinationId, int quantity)
    {
        var line = await SalesQuery().SingleOrDefaultAsync(row => row.OrderId == orderId && row.ProductId == productId);
        if (line is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid || !StockService.Transfer(line, sourceId, destinationId, quantity))
        {
            Warn("Проверьте свободный остаток и статус отправки.");
        }
        else
        {
            await db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Sales));
    }

    private IQueryable<OrderLine> SalesQuery() => db.Lines.AsSplitQuery()
        .Where(line => line.Product.SellerId == UserId)
        .Include(line => line.Order)
        .Include(line => line.Product).ThenInclude(item => item.Stocks)
        .Include(line => line.Allocations).ThenInclude(row => row.Stock);

    private async Task<bool> ApplyPhotoAsync(Product item, IFormFile? file)
    {
        if (file is null)
        {
            return true;
        }

        if (file.Length is < 12 or > 2097152)
        {
            ModelState.AddModelError(nameof(ProductForm.Photo), "Выберите изображение до 2 МБ.");
            return false;
        }

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);
        var bytes = buffer.ToArray();
        item.PhotoType = bytes switch
        {
            [0xff, 0xd8, 0xff, ..] => "image/jpeg",
            [137, 80, 78, 71, 13, 10, 26, 10, ..] => "image/png",
            [82, 73, 70, 70, _, _, _, _, 87, 69, 66, 80, ..] => "image/webp",
            _ => null
        };
        if (item.PhotoType is null)
        {
            ModelState.AddModelError(nameof(ProductForm.Photo), "Нужен файл JPEG, PNG или WebP.");
            return false;
        }

        item.Photo = bytes;
        item.Tile = null;
        return true;
    }
}
