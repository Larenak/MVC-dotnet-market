using Market.Data;
using Market.Models;
using Market.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Market.Services;

/// <summary>Создаёт и изменяет заказ вместе с его резервами в рамках одной транзакции.</summary>
public sealed class OrderService(MarketDbContext db, IConfiguration configuration)
{
    /// <summary>Расчётное время выдачи в UTC.</summary>
    public DateTime Arrival => DateTime.UtcNow.AddMinutes(Math.Clamp(configuration.GetValue("DeliveryMinutes", 2880), 1, 43200));

    /// <summary>Читает корзину с остатками, необходимыми для оформления.</summary>
    public Task<List<CartItem>> CartAsync(Guid buyerId) => db.Cart.Where(item => item.BuyerId == buyerId)
        .Include(item => item.Product).ThenInclude(item => item.Stocks)
        .OrderBy(item => item.ProductId).ToListAsync();

    /// <summary>Сверяет снимок и сохраняет заказ только при полном резервировании.</summary>
    public async Task<Order?> PlaceAsync(Guid buyerId, List<CartItem> cart, DeliveryForm form)
    {
        if (cart.Count == 0 || form.Quote != Store.Quote(cart) || !Store.Valid(form))
        {
            return null;
        }

        var order = new Order { BuyerId = buyerId, Arrival = Arrival, Shipping = Store.Shipping };
        SetDelivery(order, form);
        foreach (var item in cart)
        {
            if (!AddLine(order, item.Product, item.Quantity))
            {
                return null;
            }
        }

        order.Total = Store.Subtotal(cart) + order.Shipping;
        db.Orders.Add(order);
        db.Cart.RemoveRange(cart);
        await db.SaveChangesAsync();
        return order;
    }

    /// <summary>Ограничивает доступ владельцем и загружает состав заказа.</summary>
    public Task<Order?> FindAsync(Guid buyerId, int id) => db.Orders.AsSplitQuery()
        .Include(order => order.Lines).ThenInclude(line => line.Product).ThenInclude(product => product.Stocks)
        .Include(order => order.Lines).ThenInclude(line => line.Allocations)
        .SingleOrDefaultAsync(order => order.Id == id && order.BuyerId == buyerId);

    /// <summary>Добавляет, изменяет или удаляет позицию до отправки.</summary>
    public async Task<bool> ChangeAsync(Order order, int productId, int quantity, bool add)
    {
        if (!order.CanEdit || quantity is < 0 or > 999)
        {
            return false;
        }

        var line = order.Lines.SingleOrDefault(item => item.ProductId == productId);
        if (add)
        {
            var product = await db.Products.Include(item => item.Stocks).SingleOrDefaultAsync(item => item.Id == productId);
            if (line is not null || product is null || quantity == 0 || !AddLine(order, product, quantity))
            {
                return false;
            }
        }
        else if (line is null || (quantity == 0 && order.Lines.Count == 1) || !StockService.Resize(line, quantity))
        {
            return false;
        }
        else if (quantity == 0)
        {
            order.Lines.Remove(line);
        }

        order.Total = order.Shipping + order.Lines.Sum(item => item.UnitPrice * item.Quantity);
        await db.SaveChangesAsync();
        return true;
    }

    /// <summary>Копирует проверенные параметры выдачи.</summary>
    public static void SetDelivery(Order order, DeliveryForm form)
    {
        order.Payment = form.Payment;
        order.Pickup = form.Pickup;
        order.Comment = form.Comment?.Trim();
    }

    private static bool AddLine(Order order, Product product, int quantity)
    {
        var line = new OrderLine { Product = product, ProductId = product.Id, UnitPrice = product.Price };
        if (!StockService.Resize(line, quantity))
        {
            return false;
        }

        order.Lines.Add(line);
        return true;
    }
}
