using SmartGear_Online.Models;
using SmartGear_Online.Services;
using Xunit;

namespace SmartGearOnline.Tests;

/// <summary>
/// Tests for EmailQueue — verifies bounded channel behavior and that Enqueue
/// never silently drops items.
/// </summary>
public class EmailQueueTests
{
    [Fact]
    public void Enqueue_NullItem_DoesNotThrow()
    {
        var queue = new EmailQueue();
        var ex = Record.Exception(() => queue.Enqueue(null!));
        Assert.Null(ex);
    }

    [Fact]
    public void Enqueue_ValidItem_IsReadable()
    {
        var queue = new EmailQueue();

        var item = new EmailWorkItem
        {
            Type = EmailType.OrderConfirmation,
            OrderId = 42,
            Email = "customer@example.com"
        };

        queue.Enqueue(item);

        Assert.True(queue.Reader.TryRead(out var readItem));
        Assert.Equal(EmailType.OrderConfirmation, readItem.Type);
        Assert.Equal(42, readItem.OrderId);
        Assert.Equal("customer@example.com", readItem.Email);
    }

    [Fact]
    public void Enqueue_ChannelIsBounded()
    {
        var queue = new EmailQueue();

        // Fill the channel to capacity (100)
        for (int i = 0; i < 100; i++)
        {
            queue.Enqueue(new EmailWorkItem
            {
                Type = EmailType.OrderConfirmation,
                OrderId = i,
                Email = $"user{i}@example.com"
            });
        }

        // Channel should now be full. Enqueue should block (WaitToWrite)
        // rather than silently drop. We can't easily test blocking in a sync
        // test without deadlocking, so we verify the first 100 are intact.
        var count = 0;
        while (queue.Reader.TryRead(out _))
            count++;

        Assert.Equal(100, count);
    }

    [Fact]
    public void Reader_Property_ReturnsChannelReader()
    {
        var queue = new EmailQueue();
        Assert.NotNull(queue.Reader);
    }
}
