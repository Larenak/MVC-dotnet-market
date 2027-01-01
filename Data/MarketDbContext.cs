using Market.Models;
using Microsoft.EntityFrameworkCore;

namespace Market.Data;

/// <summary>Единица работы с предметной областью маркетплейса.</summary>
public sealed class MarketDbContext(DbContextOptions<MarketDbContext> options) : DbContext(options)
{
    /// <summary>Покупатели.</summary>
    public DbSet<Buyer> Buyers => Set<Buyer>();

    /// <summary>Продавцы.</summary>
    public DbSet<Seller> Sellers => Set<Seller>();

    /// <summary>Каталог.</summary>
    public DbSet<Product> Products => Set<Product>();

    /// <summary>Складские остатки.</summary>
    public DbSet<Stock> Stocks => Set<Stock>();

    /// <summary>Корзины.</summary>
    public DbSet<CartItem> Cart => Set<CartItem>();

    /// <summary>Заказы.</summary>
    public DbSet<Order> Orders => Set<Order>();

    /// <summary>Позиции.</summary>
    public DbSet<OrderLine> Lines => Set<OrderLine>();

    /// <summary>Складские резервы.</summary>
    public DbSet<Allocation> Allocations => Set<Allocation>();

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Buyer>().HasIndex(user => user.Email).IsUnique();
        builder.Entity<Seller>().HasIndex(user => user.Email).IsUnique();
        var products = builder.Entity<Product>();
        products.HasOne(item => item.Seller).WithMany().OnDelete(DeleteBehavior.Restrict);
        products.HasIndex(item => item.Category);
        products.Property(item => item.Price).HasPrecision(12, 2);
        products.Property(item => item.Version).IsRowVersion();
        products.ToTable(table => table.HasCheckConstraint("positive_price", "\"Price\" > 0"));

        var stocks = builder.Entity<Stock>();
        stocks.HasIndex(item => new { item.ProductId, item.Address }).IsUnique();
        stocks.HasAlternateKey(item => new { item.ProductId, item.Id });
        stocks.Property(item => item.Version).IsRowVersion();
        stocks.ToTable(table => table.HasCheckConstraint("valid_stock", "\"Quantity\" >= 0"));

        var cart = builder.Entity<CartItem>();
        cart.HasKey(item => new { item.BuyerId, item.ProductId });
        cart.HasOne<Buyer>().WithMany().HasForeignKey(item => item.BuyerId);
        cart.Property(item => item.Version).IsRowVersion();
        cart.ToTable(table => table.HasCheckConstraint("valid_cart", "\"Quantity\" BETWEEN 1 AND 999"));

        var orders = builder.Entity<Order>();
        orders.HasOne<Buyer>().WithMany().HasForeignKey(order => order.BuyerId).OnDelete(DeleteBehavior.Restrict);
        orders.Property(order => order.Version).IsRowVersion();
        orders.Property(order => order.Total).HasPrecision(18, 2);
        orders.Property(order => order.Shipping).HasPrecision(12, 2);

        var lines = builder.Entity<OrderLine>();
        lines.HasKey(line => new { line.OrderId, line.ProductId });
        lines.HasOne(line => line.Product).WithMany().OnDelete(DeleteBehavior.Restrict);
        lines.Property(line => line.UnitPrice).HasPrecision(12, 2);
        lines.ToTable(table => table.HasCheckConstraint("valid_line", "\"Quantity\" BETWEEN 1 AND 999"));

        var allocations = builder.Entity<Allocation>();
        allocations.HasKey(row => new { row.OrderId, row.ProductId, row.StockId });
        allocations.HasOne(row => row.Line).WithMany(line => line.Allocations)
            .HasForeignKey(row => new { row.OrderId, row.ProductId });
        allocations.HasOne(row => row.Stock).WithMany()
            .HasForeignKey(row => new { row.ProductId, row.StockId })
            .HasPrincipalKey(stock => new { stock.ProductId, stock.Id })
            .OnDelete(DeleteBehavior.Restrict);
        allocations.ToTable(table => table.HasCheckConstraint("valid_reserve", "\"Quantity\" > 0"));
    }

}
