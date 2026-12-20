using MeowPlace.Api.Data;
using MeowPlace.Api.Models.DTOs;
using MeowPlace.Api.Models.Entities;
using MeowPlace.Api.Repositories;
using MeowPlace.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.InMemory;
using Xunit;

namespace MeowPlace.Api.Tests.Services;

public class OrderServiceTests
{
    [Fact]
    public async Task InvalidSecondItemDoesNotReduceFirstItemStockOrPersistOrder()
    {
        await using var context = CreateContext();
        context.Products.Add(new Product { Id = "p01", Name = "Valid", Stock = 10, Price = 1000 });
        await context.SaveChangesAsync();
        var service = CreateService(context);
        var request = new CheckoutRequestDto
        {
            Email = "test@example.com",
            Address = "Test",
            Items =
            [
                new CheckoutItemDto { ProductId = "p01", Qty = 2 },
                new CheckoutItemDto { ProductId = "missing", Qty = 1 }
            ]
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateOrderAsync(request));

        Assert.Equal(10, (await context.Products.SingleAsync(p => p.Id == "p01")).Stock);
        Assert.Empty(context.Orders);
    }

    [Fact]
    public async Task InsufficientStockDoesNotPersistOrder()
    {
        await using var context = CreateContext();
        context.Products.Add(new Product { Id = "p01", Name = "Valid", Stock = 1, Price = 1000 });
        await context.SaveChangesAsync();
        var service = CreateService(context);
        var request = new CheckoutRequestDto
        {
            Email = "test@example.com",
            Address = "Test",
            Items = [new CheckoutItemDto { ProductId = "p01", Qty = 2 }]
        };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateOrderAsync(request));

        Assert.Contains("p01", exception.Message);
        Assert.Contains("1", exception.Message);
        Assert.Contains("2", exception.Message);
        Assert.Empty(context.Orders);
        Assert.Equal(1, (await context.Products.SingleAsync(p => p.Id == "p01")).Stock);
    }

    [Fact]
    public async Task OrderStatusEnforcesStepByStepProgressionAndBlocksDowngrade()
    {
        var order = new Order
        {
            Id = "MP-TEST1",
            Status = Models.Enums.OrderStatus.Dibayar
        };

        // Tidak boleh lompat dari Dibayar ke Sampai
        Assert.Throws<InvalidOperationException>(() => order.UpdateStatus(Models.Enums.OrderStatus.Sampai));

        // Step-by-step valid: Dibayar -> Dikemas -> Dikirim -> Sampai
        order.UpdateStatus(Models.Enums.OrderStatus.Dikemas);
        Assert.Equal(Models.Enums.OrderStatus.Dikemas, order.Status);

        order.UpdateStatus(Models.Enums.OrderStatus.Dikirim, "JNE999");
        Assert.Equal(Models.Enums.OrderStatus.Dikirim, order.Status);
        Assert.Equal("JNE999", order.Resi);

        order.UpdateStatus(Models.Enums.OrderStatus.Sampai);
        Assert.Equal(Models.Enums.OrderStatus.Sampai, order.Status);

        // Setelah Sampai, tidak boleh turun kembali ke Dikirim
        Assert.Throws<InvalidOperationException>(() => order.UpdateStatus(Models.Enums.OrderStatus.Dikirim));
    }

    private static OrderService CreateService(MeowPlaceDbContext context)
    {
        return new OrderService(
            new OrderRepository(context),
            new ProductRepository(context),
            context);
    }

    private static MeowPlaceDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<MeowPlaceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new MeowPlaceDbContext(options);
    }
}
