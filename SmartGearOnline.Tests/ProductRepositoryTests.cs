using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using SmartGear_Online.Data;
using SmartGear_Online.Models;
using SmartGear_Online.Repositories;
using Xunit;

namespace SmartGearOnline.Tests;

/// <summary>
/// Tests for ProductRepository — pagination, search, category filtering, and cache invalidation.
/// Uses real EF Core against in-memory SQLite via TestDb. Note: ApplicationDbContext seeds
/// 2 active products (Nike Jersey, Adidas Shoe), so counts include them.
/// </summary>
public class ProductRepositoryTests
{
    private static ProductRepository CreateRepository(ApplicationDbContext context)
    {
        return new ProductRepository(
            context,
            NullLogger<ProductRepository>.Instance,
            new MemoryCache(new MemoryCacheOptions()));
    }

    [Fact]
    public async Task GetProductsAsync_PaginatesAtDatabaseLevel()
    {
        using var context = TestDb.CreateContext();

        // Seed 25 active products (IDs 5001-5025 to avoid seed data IDs 1-2)
        for (int i = 1; i <= 25; i++)
        {
            context.Products.Add(new Product
            {
                ProductId = 5000 + i,
                ProductName = $"ZZZ Product {i}",
                Category = "Gear",
                Price = 10 + i,
                Description = $"Description for product {i}.",
                ImageUrl = "https://example.com/img.png",
                QuantityInStock = 10,
                ReorderLevel = 3,
                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                UpdatedDate = DateTime.UtcNow
            });
        }
        await context.SaveChangesAsync();

        var repo = CreateRepository(context);

        // Page 1, size 10 — alphabetically, "ZZZ Product 1" comes after seed products
        var page1 = await repo.GetProductsAsync(1, 10);
        Assert.Equal(10, page1.Count);

        // Page 2, size 10
        var page2 = await repo.GetProductsAsync(2, 10);
        Assert.Equal(10, page2.Count);

        // Page 3, size 10 — 27 total active (25 new + 2 seed), page 3 has 7
        var page3 = await repo.GetProductsAsync(3, 10);
        Assert.Equal(7, page3.Count);
    }

    [Fact]
    public async Task GetProductsAsync_ExcludesInactiveProducts()
    {
        using var context = TestDb.CreateContext();

        context.Products.Add(new Product
        {
            ProductId = 5001,
            ProductName = "Active Product",
            Category = "Gear",
            Price = 10m,
            Description = "Active.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        context.Products.Add(new Product
        {
            ProductId = 5002,
            ProductName = "Inactive Product",
            Category = "Gear",
            Price = 10m,
            Description = "Inactive.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = false,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var repo = CreateRepository(context);
        var products = await repo.GetProductsAsync(1, 10);

        // 2 seed active + 1 new active = 3 active total
        Assert.Equal(3, products.Count);
        Assert.All(products, p => Assert.True(p.IsActive));
        Assert.DoesNotContain(products, p => p.ProductName == "Inactive Product");
    }

    [Fact]
    public async Task GetProductCountAsync_ReturnsActiveCountOnly()
    {
        using var context = TestDb.CreateContext();

        context.Products.Add(new Product
        {
            ProductId = 5011,
            ProductName = "Active 1",
            Category = "Gear",
            Price = 10m,
            Description = "A.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        context.Products.Add(new Product
        {
            ProductId = 5012,
            ProductName = "Active 2",
            Category = "Gear",
            Price = 10m,
            Description = "B.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        context.Products.Add(new Product
        {
            ProductId = 5013,
            ProductName = "Inactive",
            Category = "Gear",
            Price = 10m,
            Description = "C.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = false,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var repo = CreateRepository(context);
        var count = await repo.GetProductCountAsync();

        // 2 seed active + 2 new active = 4 active total
        Assert.Equal(4, count);
    }

    [Fact]
    public async Task GetProductByIdAsync_ReturnsNullForInactiveProduct()
    {
        using var context = TestDb.CreateContext();

        context.Products.Add(new Product
        {
            ProductId = 5021,
            ProductName = "Inactive Product",
            Category = "Gear",
            Price = 10m,
            Description = "A.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = false,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var repo = CreateRepository(context);
        var product = await repo.GetProductByIdAsync(5021);

        Assert.Null(product);
    }

    [Fact]
    public async Task GetProductByIdIncludingInactiveAsync_ReturnsInactiveProduct()
    {
        using var context = TestDb.CreateContext();

        context.Products.Add(new Product
        {
            ProductId = 5031,
            ProductName = "Inactive Product",
            Category = "Gear",
            Price = 10m,
            Description = "A.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = false,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var repo = CreateRepository(context);
        var product = await repo.GetProductByIdIncludingInactiveAsync(5031);

        Assert.NotNull(product);
        Assert.False(product.IsActive);
    }

    [Fact]
    public async Task SearchProductsAsync_ReturnsMatchingProducts()
    {
        using var context = TestDb.CreateContext();

        context.Products.Add(new Product
        {
            ProductId = 5041,
            ProductName = "Nike Soccer Jersey",
            Category = "Jerseys",
            Price = 89.99m,
            Description = "Team jersey.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        context.Products.Add(new Product
        {
            ProductId = 5042,
            ProductName = "Adidas Running Shoe",
            Category = "Shoes",
            Price = 129.99m,
            Description = "Soccer cleats.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var repo = CreateRepository(context);

        // "Nike" matches seed "Nike Custom Jersey 2024" + new "Nike Soccer Jersey" = 2
        var byName = await repo.SearchProductsAsync("Nike");
        Assert.Equal(2, byName.Count);
        Assert.Contains(byName, p => p.ProductName == "Nike Soccer Jersey");

        // "cleats" matches only the new Adidas description
        var byDesc = await repo.SearchProductsAsync("cleats");
        Assert.Single(byDesc);
        Assert.Equal("Adidas Running Shoe", byDesc[0].ProductName);

        // Inactive product should not appear
        context.Products.Add(new Product
        {
            ProductId = 5043,
            ProductName = "Inactive Match",
            Category = "Gear",
            Price = 10m,
            Description = "Nike gear.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = false,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var afterInactive = await repo.SearchProductsAsync("Nike");
        Assert.Equal(2, afterInactive.Count);
    }

    [Fact]
    public async Task GetProductsByCategoryAsync_ReturnsCategoryProducts()
    {
        using var context = TestDb.CreateContext();

        context.Products.Add(new Product
        {
            ProductId = 5051,
            ProductName = "Jersey A",
            Category = "Jerseys",
            Price = 89.99m,
            Description = "A.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        context.Products.Add(new Product
        {
            ProductId = 5052,
            ProductName = "Jersey B",
            Category = "Jerseys",
            Price = 99.99m,
            Description = "B.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var repo = CreateRepository(context);
        var jerseys = await repo.GetProductsByCategoryAsync("Jerseys");

        // Seed has 1 Jersey + 2 new = 3 total
        Assert.Equal(3, jerseys.Count);
        Assert.All(jerseys, j => Assert.Equal("Jerseys", j.Category));
    }

    [Fact]
    public async Task ProductNameExistsAsync_ReturnsTrueForExistingName()
    {
        using var context = TestDb.CreateContext();

        context.Products.Add(new Product
        {
            ProductId = 5061,
            ProductName = "Unique Product Name",
            Category = "Gear",
            Price = 10m,
            Description = "A.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var repo = CreateRepository(context);

        Assert.True(await repo.ProductNameExistsAsync("Unique Product Name"));
        Assert.False(await repo.ProductNameExistsAsync("Non-existent Name"));
        Assert.False(await repo.ProductNameExistsAsync(""));
    }

    [Fact]
    public async Task AddProductAsync_InvalidatesCache()
    {
        using var context = TestDb.CreateContext();
        var repo = CreateRepository(context);

        // Seed one product
        context.Products.Add(new Product
        {
            ProductId = 5071,
            ProductName = "Existing Product",
            Category = "Gear",
            Price = 10m,
            Description = "A.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        // First call caches the page (2 seed + 1 new = 3 active)
        var before = await repo.GetProductsAsync(1, 10);
        Assert.Equal(3, before.Count);

        // Add a new product
        await repo.AddProductAsync(new Product
        {
            ProductId = 5072,
            ProductName = "New Product",
            Category = "Gear",
            Price = 20m,
            Description = "B.",
            ImageUrl = "https://example.com/img.png",
            QuantityInStock = 10,
            ReorderLevel = 3,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        });

        // New product should appear after cache invalidation (2 seed + 2 new = 4 active)
        var after = await repo.GetProductsAsync(1, 10);
        Assert.Equal(4, after.Count);
        Assert.Contains(after, p => p.ProductName == "New Product");
    }
}
