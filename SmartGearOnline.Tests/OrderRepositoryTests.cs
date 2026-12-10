using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SmartGear_Online.Data;
using SmartGear_Online.Models;
using SmartGear_Online.Repositories;
using Xunit;

namespace SmartGearOnline.Tests;

/// <summary>
/// Tests for OrderRepository — customer orders, recent orders, and order by ID.
/// </summary>
public class OrderRepositoryTests
{
    private static OrderRepository CreateRepository(ApplicationDbContext context)
    {
        return new OrderRepository(context, NullLogger<OrderRepository>.Instance);
    }

    [Fact]
    public async Task GetCustomerOrdersAsync_ReturnsOnlyCustomerOrders()
    {
        using var context = TestDb.CreateContext();
        TestDb.SeedCustomer(context);

        var product = TestDb.SeedProduct(context, 3001, price: 100, stock: 10);

        // Customer 1 orders
        TestDb.CreateOrder(context, product, 2, OrderStatus.Pending);
        TestDb.CreateOrder(context, product, 1, OrderStatus.Delivered);

        // Customer 2 order (different user)
        context.Users.Add(new ApplicationUser
        {
            Id = "customer-2",
            UserName = "customer-2",
            NormalizedUserName = "CUSTOMER-2",
            Email = "customer-2@example.com",
            NormalizedEmail = "CUSTOMER-2@EXAMPLE.COM",
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
            FullName = "Customer Two"
        });
        context.SaveChanges();

        var order2 = new Order
        {
            CustomerId = "customer-2",
            Status = OrderStatus.Pending,
            TotalPrice = 50m,
            ShippingAddress = "2 Main Street",
            ShippingMethod = "Standard",
            UpdatedDate = DateTime.UtcNow
        };
        context.Orders.Add(order2);
        context.SaveChanges();

        context.OrderItems.Add(new OrderItem
        {
            OrderId = order2.OrderId,
            ProductId = product.ProductId,
            Quantity = 1,
            UnitPrice = 50m
        });
        context.SaveChanges();

        var repo = CreateRepository(context);

        var customer1Orders = await repo.GetCustomerOrdersAsync("customer-1");
        Assert.Equal(2, customer1Orders.Count);

        var customer2Orders = await repo.GetCustomerOrdersAsync("customer-2");
        Assert.Single(customer2Orders);
    }

    [Fact]
    public async Task GetRecentOrdersAsync_ReturnsLimitedCountOrderedByDate()
    {
        using var context = TestDb.CreateContext();
        TestDb.SeedCustomer(context);

        var product = TestDb.SeedProduct(context, 3011, price: 100, stock: 10);

        // Create 5 orders with different dates
        for (int i = 1; i <= 5; i++)
        {
            var order = new Order
            {
                CustomerId = "customer-1",
                Status = OrderStatus.Pending,
                TotalPrice = i * 100m,
                ShippingAddress = $"{i} Main Street",
                ShippingMethod = "Standard",
                OrderDate = DateTime.UtcNow.AddDays(-i),
                UpdatedDate = DateTime.UtcNow
            };
            context.Orders.Add(order);
            context.SaveChanges();

            context.OrderItems.Add(new OrderItem
            {
                OrderId = order.OrderId,
                ProductId = product.ProductId,
                Quantity = i,
                UnitPrice = 100m
            });
            context.SaveChanges();
        }

        var repo = CreateRepository(context);

        var recent = await repo.GetRecentOrdersAsync(3);
        Assert.Equal(3, recent.Count);

        // Most recent first (OrderDate descending)
        Assert.True(recent[0].OrderDate >= recent[1].OrderDate);
        Assert.True(recent[1].OrderDate >= recent[2].OrderDate);
    }

    [Fact]
    public async Task GetOrderByIdAsync_IncludesOrderItemsAndProduct()
    {
        using var context = TestDb.CreateContext();
        TestDb.SeedCustomer(context);

        var product = TestDb.SeedProduct(context, 3021, price: 100, stock: 10);
        var order = TestDb.CreateOrder(context, product, 3, OrderStatus.Confirmed);

        var repo = CreateRepository(context);
        var fetched = await repo.GetOrderByIdAsync(order.OrderId);

        Assert.NotNull(fetched);
        Assert.Equal(order.OrderId, fetched.OrderId);
        Assert.Single(fetched.OrderItems);
        Assert.Equal(product.ProductId, fetched.OrderItems.First().ProductId);
        Assert.Equal(3, fetched.OrderItems.First().Quantity);
    }

    [Fact]
    public async Task GetOrderByIdAsync_ReturnsNullForUnknownOrder()
    {
        using var context = TestDb.CreateContext();
        var repo = CreateRepository(context);

        var result = await repo.GetOrderByIdAsync(999999);
        Assert.Null(result);
    }
}
