using Microsoft.EntityFrameworkCore;
using SmartGear_Online.Models;
using SmartGear_Online.Services;
using Xunit;

namespace SmartGearOnline.Tests;

/// <summary>
/// Additional edge-case tests for OrderService — business limits,
/// concurrency, and terminal state guards.
/// </summary>
public class OrderServiceEdgeCaseTests
{
    [Fact]
    public async Task PlaceOrder_ExceedsMaxOrderValue_ThrowsAndPersistsNothing()
    {
        using var context = TestDb.CreateContext();
        var service = TestDb.CreateService(context);
        TestDb.SeedCustomer(context);

        // Override max order value to a low threshold
        var settings = Microsoft.Extensions.Options.Options.Create(new OrderSettings
        {
            MaxOrderValue = 50m
        });
        var svc = new OrderService(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<OrderService>.Instance,
            settings,
            Microsoft.Extensions.Options.Options.Create(new DiscountSettings
            {
                Codes = new List<DiscountCode>
                {
                    new() { Code = "WELCOME10", Type = "Percentage", Value = 10, IsActive = true }
                }
            }),
            new SimulatedPaymentGateway(Microsoft.Extensions.Logging.Abstractions.NullLogger<SimulatedPaymentGateway>.Instance),
            context);

        var product = TestDb.SeedProduct(context, 4001, price: 100, stock: 10);
        var cart = new ShoppingCart();
        cart.AddItem(TestDb.CartItemFor(product, 1)); // $100 > $50 max

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => svc.PlaceOrderAsync("customer-1", cart, TestDb.ValidCheckout()));

        Assert.Equal(0, await context.Orders.CountAsync());
        Assert.Equal(10, (await context.Products.AsNoTracking()
            .SingleAsync(p => p.ProductId == product.ProductId)).QuantityInStock);
    }

    [Fact]
    public async Task PlaceOrder_ExceedsMaxItemsPerOrder_ThrowsAndPersistsNothing()
    {
        using var context = TestDb.CreateContext();
        var service = TestDb.CreateService(context);
        TestDb.SeedCustomer(context);

        var settings = Microsoft.Extensions.Options.Options.Create(new OrderSettings
        {
            MaxItemsPerOrder = 3
        });
        var svc = new OrderService(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<OrderService>.Instance,
            settings,
            Microsoft.Extensions.Options.Options.Create(new DiscountSettings
            {
                Codes = new List<DiscountCode>()
            }),
            new SimulatedPaymentGateway(Microsoft.Extensions.Logging.Abstractions.NullLogger<SimulatedPaymentGateway>.Instance),
            context);

        var product = TestDb.SeedProduct(context, 4002, price: 10, stock: 10);
        var cart = new ShoppingCart();
        cart.AddItem(TestDb.CartItemFor(product, 5)); // 5 items > 3 max

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => svc.PlaceOrderAsync("customer-1", cart, TestDb.ValidCheckout()));

        Assert.Equal(0, await context.Orders.CountAsync());
    }

    [Fact]
    public async Task UpdateStatus_CancelThenReconfirm_Fails()
    {
        using var context = TestDb.CreateContext();
        var service = TestDb.CreateService(context);
        var product = TestDb.SeedProduct(context, 4004, price: 100, stock: 5);
        var order = TestDb.CreateOrder(context, product, 2, OrderStatus.Pending);

        // Cancel first
        var cancelResult = await service.UpdateStatusAsync(order.OrderId, OrderStatus.Cancelled, "admin-1");
        Assert.True(cancelResult.Success);

        // Cannot move from Cancelled to anything
        var result = await service.UpdateStatusAsync(order.OrderId, OrderStatus.Confirmed, "admin-2");
        Assert.False(result.Success);
    }

    [Fact]
    public async Task CalculateOrderTotals_NullCart_ReturnsZeros()
    {
        using var context = TestDb.CreateContext();
        var service = TestDb.CreateService(context);

        var totals = await service.CalculateOrderTotalsAsync(null!, "Standard");

        Assert.Equal(0, totals.Subtotal);
        Assert.Equal(0, totals.GrandTotal);
    }

    [Fact]
    public async Task ApplyDiscount_CodeLongerThan32Chars_ReturnsInvalid()
    {
        using var context = TestDb.CreateContext();
        var service = TestDb.CreateService(context);

        var result = service.ApplyDiscount(new string('X', 33), 100);
        Assert.False(result.IsValid);
    }
}
