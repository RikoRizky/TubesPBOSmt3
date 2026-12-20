using MeowPlace.Api.Models.Entities;
using MeowPlace.Api.Services;
using Xunit;

namespace MeowPlace.Api.Tests.Services;

public class ProductMappingTests
{
    [Fact]
    public void ProductMappingIncludesPetAndImage()
    {
        var product = new Product
        {
            Id = "p07",
            Name = "Makanan Kering Anjing Dewasa",
            Pet = "anjing",
            Image = "assets/images/products/p07.jpg"
        };

        var dto = product.ToDto();

        Assert.Equal("anjing", dto.Pet);
        Assert.Equal("assets/images/products/p07.jpg", dto.Image);
    }
}
