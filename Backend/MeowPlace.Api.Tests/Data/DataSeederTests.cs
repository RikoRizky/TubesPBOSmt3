using MeowPlace.Api.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MeowPlace.Api.Tests.Data;

public class DataSeederTests
{
    [Fact]
    public void SeedCreatesTwentyThreeProductsAndDoesNotOverwriteExistingStock()
    {
        var options = new DbContextOptionsBuilder<MeowPlaceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new MeowPlaceDbContext(options);

        DataSeeder.Seed(context);

        Assert.Equal(23, context.Products.Count());

        var p01 = context.Products.Single(p => p.Id == "p01");
        p01.Stock = 12;
        context.SaveChanges();

        DataSeeder.Seed(context);

        Assert.Equal(23, context.Products.Count());
        Assert.Equal(12, context.Products.Single(p => p.Id == "p01").Stock);
    }
}
