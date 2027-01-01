using System.Security.Cryptography;
using Market.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Market.Data;

/// <summary>Отдельное, однократное наполнение учебной витрины по команде --demo.</summary>
internal static class DemoCatalog
{
    internal static async Task SeedAsync(MarketDbContext db, IPasswordHasher<Account> hasher)
    {
        const string email = "shop@example.test";
        if (await db.Sellers.AnyAsync(user => user.Email == email))
        {
            Console.WriteLine("Демонстрационный магазин уже существует. Каталог не изменён.");
            return;
        }

        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(10));
        var seller = new Seller { Email = email, Name = "NiceWay", Phone = "+70000000000" };
        seller.PasswordHash = hasher.HashPassword(seller, password);
        Product[] products =
        [
            Item(0, "Беспроводные наушники Air Wave", "Электроника", 5490, 245, "Мягкие амбушюры и регулируемое оголовье. До 30 часов музыки на одном заряде."),
            Item(1, "Кроссовки для бега Motion", "Обувь", 4290, 520, "Лёгкая сетка, упругая подошва. Размер 40, цвет кремовый с оранжевым."),
            Item(2, "Настольная лампа Dune", "Дом", 2790, 930, "Синий металлический плафон для мягкого рассеянного света. Высота 28 см."),
            Item(3, "Термокружка с трубочкой, 900 мл", "Дом", 1690, 420, "Двойная стенка из нержавеющей стали. Съёмная крышка и удобная ручка."),
            Item(4, "Фотоаппарат Focus M1", "Электроника", 46990, 490, "Компактная беззеркальная камера для путешествий с объективом 35 мм."),
            Item(5, "Худи из хлопка, унисекс", "Одежда", 2390, 600, "Размер M. Свободный крой, большой передний карман и мягкий начёс."),
            Item(6, "Парфюмерная вода Rose, 50 мл", "Красота", 3190, 190, "Цветочная композиция с нотами розы и пиона."),
            Item(7, "Городской рюкзак Line, 20 л", "Аксессуары", 2590, 540, "Мягкие лямки и отделение под ноутбук до 14 дюймов."),
            Item(8, "Портативная колонка Beat", "Электроника", 3690, 610, "Bluetooth, стереозвук, петля для переноски."),
            Item(9, "Гантели для фитнеса, 2 × 2 кг", "Спорт", 1490, 4000, "Противоскользящее покрытие из неопрена для домашних тренировок."),
            Item(10, "Набор керамических салатников", "Дом", 1990, 1320, "Три миски разного объёма с крапчатой глазурью."),
            Item(11, "Женская сумка Mini", "Аксессуары", 3890, 510, "Красная сумка с короткими ручками и застёжкой на молнию."),
            Item(12, "Внутриканальные наушники Duo", "Электроника", 2490, 58, "Белые беспроводные наушники с кейсом для зарядки."),
            Item(13, "Коврик для йоги, 6 мм", "Спорт", 1290, 790, "Рельефная поверхность, длина 180 см. Легко свернуть после занятия."),
            Item(14, "Кожаные лоферы Classic", "Обувь", 5890, 720, "Коричневые туфли из гладкой кожи. Размер 42."),
            Item(15, "Плюшевый медвежонок, 35 см", "Детям", 990, 260, "Мягкая игрушка с кремовым бантом для детей от трёх лет.")
        ];
        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var product in products.Reverse())
        {
            product.Seller = seller;
            db.Products.Add(product);
            await db.SaveChangesAsync();
        }

        await transaction.CommitAsync();
        Console.WriteLine($"Создано 16 демонстрационных товаров. Продавец {email}, пароль {password}");
    }

    private static Product Item(int tile, string name, string category, decimal price, int weight, string description) =>
        new()
        {
            Tile = tile,
            Name = name,
            Category = category,
            Price = price,
            Description = description,
            Weight = weight,
            Warranty = category == "Электроника" ? 12 : 0,
            Country = "Китай",
            Stocks =
            [
                new Stock { Address = "Пермь, Складская, 1", Quantity = 10 },
                new Stock { Address = "Пермь, Промышленная, 2", Quantity = 5 }
            ]
        };
}
