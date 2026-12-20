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

    [Fact]
    public async Task CreateUpdateAndDeleteProductSyncsActiveInventoryAndLogsOperations()
    {
        await using var context = CreateContext();
        var logService = new OperationalLogService(context);
        var service = new InventoryService(new ProductRepository(context), logService);

        var created = await service.CreateProductAsync(new Models.DTOs.UpsertProductDto
        {
            Name = "Snack Kucing Baru",
            Pet = "kucing",
            Category = "camilan",
            Price = 25000,
            Stock = 15,
            Badge = "Baru"
        });

        Assert.Equal("p01", created.Id);
        Assert.Equal(15, created.Stock);

        var updated = await service.UpdateProductAsync(created.Id, new Models.DTOs.UpsertProductDto
        {
            Name = "Snack Kucing Premium",
            Pet = "kucing",
            Category = "camilan",
            Price = 30000,
            Stock = 20
        });

        Assert.NotNull(updated);
        Assert.Equal("Snack Kucing Premium", updated.Name);
        Assert.Equal(20, updated.Stock);

        var deleted = await service.DeleteProductAsync(created.Id);
        Assert.True(deleted);
        Assert.Empty(await service.GetInventoryListAsync());

        var logs = (await logService.GetLogsAsync()).ToList();
        Assert.Equal(3, logs.Count);
        Assert.Contains(logs, l => l.ActivityType == "PRODUK_TAMBAH");
        Assert.Contains(logs, l => l.ActivityType == "PRODUK_UBAH");
        Assert.Contains(logs, l => l.ActivityType == "PRODUK_HAPUS");
    }

    private static MeowPlaceDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<MeowPlaceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new MeowPlaceDbContext(options);
    }
}
