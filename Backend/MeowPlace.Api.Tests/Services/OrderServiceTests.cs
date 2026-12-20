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
