using Market.Models;

namespace Market.Services;

/// <summary>Поддерживает равенство количества позиции сумме складских резервов.</summary>
public static class StockService
{
    /// <summary>Возвращает товар в свободный остаток и снимает распределение.</summary>
    public static void Release(OrderLine line)
    {
        foreach (var row in line.Allocations)
        {
            row.Stock.Quantity += row.Quantity;
        }

        line.Allocations.Clear();
    }

    /// <summary>Уменьшает заказ с последних складов или резервирует доступные единицы по порядку.</summary>
    public static bool Resize(OrderLine line, int target)
    {
        var difference = target - line.Quantity;
        if (difference > line.Product.Stocks.Sum(stock => stock.Quantity))
        {
            return false;
        }

        if (difference > 0)
        {
            foreach (var stock in line.Product.Stocks.OrderBy(stock => stock.Id))
            {
                difference -= Reserve(line, stock, difference);
                if (difference == 0)
                {
                    break;
                }
            }
        }
        else
        {
            foreach (var row in line.Allocations.OrderByDescending(row => row.StockId).ToArray())
            {
                difference += Reduce(line, row, -difference);
                if (difference == 0)
                {
                    break;
                }
            }
        }

        line.Quantity = target;
        return true;
    }

    /// <summary>Перемещает резерв без изменения цены или общего количества.</summary>
    public static bool Transfer(OrderLine line, int sourceId, int destinationId, int quantity)
    {
        var source = line.Allocations.SingleOrDefault(row => row.StockId == sourceId);
        var destination = line.Product.Stocks.SingleOrDefault(stock => stock.Id == destinationId);
        if (!line.Order.CanEdit || source is null || destination is null || sourceId == destinationId ||
            quantity < 1 || quantity > source.Quantity || quantity > destination.Quantity)
        {
            return false;
        }

        Reduce(line, source, quantity);
        Reserve(line, destination, quantity);
        return true;
    }

    private static int Reserve(OrderLine line, Stock stock, int requested)
    {
        var amount = Math.Min(stock.Quantity, requested);
        if (amount == 0)
        {
            return 0;
        }

        var row = line.Allocations.SingleOrDefault(item => item.StockId == stock.Id);
        if (row is null)
        {
            row = new Allocation { Stock = stock, StockId = stock.Id };
            line.Allocations.Add(row);
        }

        stock.Quantity -= amount;
        row.Quantity += amount;
        return amount;
    }

    private static int Reduce(OrderLine line, Allocation row, int requested)
    {
        var amount = Math.Min(row.Quantity, requested);
        row.Stock.Quantity += amount;
        row.Quantity -= amount;
        if (row.Quantity == 0)
        {
            line.Allocations.Remove(row);
        }

        return amount;
    }
}
