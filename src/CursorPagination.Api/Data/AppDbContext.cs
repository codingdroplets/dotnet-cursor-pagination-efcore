using CursorPagination.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CursorPagination.Api.Data;

/// <summary>
/// EF Core database context for the Cursor Pagination sample.
/// Uses InMemory provider for the demo; swap to UseSqlServer for production.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.Id);

            // In SQL Server, this index makes cursor pagination O(1) for Id-based seeks.
            // The annotation is informational here (InMemory ignores it).
            entity.HasIndex(p => p.Id).IsUnique().HasDatabaseName("IX_Products_Id");
            entity.HasIndex(p => new { p.CreatedAt, p.Id }).HasDatabaseName("IX_Products_CreatedAt_Id");

            entity.Property(p => p.Name).IsRequired().HasMaxLength(200);
            entity.Property(p => p.Category).IsRequired().HasMaxLength(100);
            entity.Property(p => p.Price).HasPrecision(18, 2);
        });

        // Seed 50 products for demo purposes
        SeedData(modelBuilder);
    }

    private static void SeedData(ModelBuilder modelBuilder)
    {
        var categories = new[] { "Electronics", "Clothing", "Books", "Home & Garden", "Sports" };
        var products = Enumerable.Range(1, 50).Select(i => new Product
        {
            Id = i,
            Name = $"Product {i:D3}",
            Category = categories[(i - 1) % categories.Length],
            Price = Math.Round(9.99m + (i * 3.75m), 2),
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(i - 1)
        }).ToArray();

        modelBuilder.Entity<Product>().HasData(products);
    }
}
