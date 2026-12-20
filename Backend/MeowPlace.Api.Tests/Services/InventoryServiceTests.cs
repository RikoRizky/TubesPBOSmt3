using MeowPlace.Api.Data;
using MeowPlace.Api.Models.Entities;
using MeowPlace.Api.Repositories;
using MeowPlace.Api.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MeowPlace.Api.Tests.Services;

public class InventoryServiceTests
{
    [Fact]
    public async Task AddStockIncreasesExistingProductStock()
    {
        await using var context = CreateContext();
        context.Products.Add(new Product { Id = "p01", Name = "Test", Stock = 12 });
        await context.SaveChangesAsync();
        var service = new InventoryService(new ProductRepository(context));

        var result = await service.AddStockAsync("p01", 5);

        Assert.NotNull(result);
        Assert.Equal(17, result.Stock);
        Assert.Equal(17, (await context.Products.SingleAsync(p => p.Id == "p01")).Stock);
    }

    [Fact]
    public async Task AddStockReturnsNullForUnknownProduct()
    {
        await using var context = CreateContext();
        var service = new InventoryService(new ProductRepository(context));

        var result = await service.AddStockAsync("missing", 5);

        Assert.Null(result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task AddStockRejectsNonPositiveQuantityWithoutSaving(int quantity)
    {
        await using var context = CreateContext();
        context.Products.Add(new Product { Id = "p01", Name = "Test", Stock = 12 });
        await context.SaveChangesAsync();
        var service = new InventoryService(new ProductRepository(context));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.AddStockAsync("p01", quantity));
        Assert.Equal(12, (await context.Products.SingleAsync(p => p.Id == "p01")).Stock);
    }

    [Fact]
    public async Task UpdateStockRejectsNegativeTotalWithoutSaving()
    {
        await using var context = CreateContext();
        context.Products.Add(new Product { Id = "p01", Name = "Test", Stock = 12 });
        await context.SaveChangesAsync();
        var service = new InventoryService(new ProductRepository(context));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.UpdateStockAsync("p01", -1, null));
        Assert.Equal(12, (await context.Products.SingleAsync(p => p.Id == "p01")).Stock);
    }

    private static MeowPlaceDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<MeowPlaceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new MeowPlaceDbContext(options);
    }
}
