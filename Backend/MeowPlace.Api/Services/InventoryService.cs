using System.Text.RegularExpressions;
using MeowPlace.Api.Models.DTOs;
using MeowPlace.Api.Models.Entities;
using MeowPlace.Api.Models.Enums;
using MeowPlace.Api.Repositories;

namespace MeowPlace.Api.Services;

public interface IInventoryService
{
    Task<IEnumerable<ProductDto>> GetInventoryListAsync();
    Task<ProductDto> CreateProductAsync(UpsertProductDto dto);
    Task<ProductDto?> UpdateProductAsync(string productId, UpsertProductDto dto);
    Task<bool> DeleteProductAsync(string productId);
    Task<ProductDto?> UpdateStockAsync(string productId, int stock, decimal? price);
    Task<ProductDto?> AddStockAsync(string productId, int quantity);
    Task<IEnumerable<ProductDto>> GetLowStockProductsAsync(int threshold = 10);
}

public class InventoryService : IInventoryService
{
    private readonly IProductRepository _productRepository;
    private readonly IOperationalLogService? _logService;

    public InventoryService(IProductRepository productRepository, IOperationalLogService? logService = null)
    {
        _productRepository = productRepository;
        _logService = logService;
    }

    public async Task<IEnumerable<ProductDto>> GetInventoryListAsync()
    {
        var products = await _productRepository.GetActiveProductsAsync();
        return products.OrderBy(p => p.Id, StringComparer.OrdinalIgnoreCase).Select(p => p.ToDto());
    }

    public async Task<ProductDto> CreateProductAsync(UpsertProductDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            throw new ArgumentException("Nama produk wajib diisi.");
        }

        var allProducts = (await _productRepository.GetAllAsync()).ToList();
        var id = string.IsNullOrWhiteSpace(dto.Id)
            ? GenerateNextProductId(allProducts)
            : dto.Id.Trim();

        if (allProducts.Any(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"ID produk '{id}' sudah digunakan.");
        }

        var product = new Product
        {
            Id = id,
            Name = dto.Name.Trim(),
            Pet = NormalizePet(dto.Pet),
            Category = ParseCategory(dto.Category),
            Price = dto.Price,
            OldPrice = dto.OldPrice is > 0 ? dto.OldPrice : null,
            Stock = dto.Stock,
            Badge = string.IsNullOrWhiteSpace(dto.Badge) ? null : dto.Badge.Trim(),
            Image = string.IsNullOrWhiteSpace(dto.Image) ? "assets/images/products/p01.jpg" : dto.Image.Trim(),
            Tint = string.IsNullOrWhiteSpace(dto.Tint) ? "#FFE9D6" : dto.Tint.Trim(),
            Rating = 5.0,
            ReviewsCount = 0,
            IsActive = true
        };

        await _productRepository.AddAsync(product);

        if (_logService != null)
        {
            await _logService.RecordAsync(
                "PRODUK_TAMBAH",
                "inventaris",
                product.Id,
                "Admin",
                $"Menambahkan produk baru: {product.Name} (Stok awal: {product.Stock})",
                product.Stock,
                product.Price);
        }

        return product.ToDto();
    }

    public async Task<ProductDto?> UpdateProductAsync(string productId, UpsertProductDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            throw new ArgumentException("Nama produk wajib diisi.");
        }

        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null || !product.IsActive) return null;

        var oldStock = product.Stock;
        product.Name = dto.Name.Trim();
        product.Pet = NormalizePet(dto.Pet);
        product.Category = ParseCategory(dto.Category);
        product.Price = dto.Price;
        product.OldPrice = dto.OldPrice is > 0 ? dto.OldPrice : null;
        product.Stock = dto.Stock;
        product.Badge = string.IsNullOrWhiteSpace(dto.Badge) ? null : dto.Badge.Trim();
        if (!string.IsNullOrWhiteSpace(dto.Image))
        {
            product.Image = dto.Image.Trim();
        }
        if (!string.IsNullOrWhiteSpace(dto.Tint))
        {
            product.Tint = dto.Tint.Trim();
        }
        product.UpdatedAt = DateTime.UtcNow;

        await _productRepository.UpdateAsync(product);

        if (_logService != null)
        {
            var delta = product.Stock - oldStock;
            await _logService.RecordAsync(
                "PRODUK_UBAH",
                "inventaris",
                product.Id,
                "Admin",
                $"Memperbarui produk {product.Name} (Harga: Rp{product.Price:N0}, Stok: {oldStock} → {product.Stock})",
                delta != 0 ? delta : null,
                product.Price);
        }

        return product.ToDto();
    }

    public async Task<bool> DeleteProductAsync(string productId)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null || !product.IsActive) return false;

        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;
        await _productRepository.UpdateAsync(product);

        if (_logService != null)
        {
            await _logService.RecordAsync(
                "PRODUK_HAPUS",
                "inventaris",
                product.Id,
                "Admin",
                $"Menghapus/menonaktifkan produk: {product.Name}",
                -product.Stock,
                null);
        }

        return true;
    }

    public async Task<ProductDto?> UpdateStockAsync(string productId, int stock, decimal? price)
    {
        if (stock < 0) throw new ArgumentOutOfRangeException(nameof(stock), "Stok akhir tidak boleh kurang dari 0.");
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null || !product.IsActive) return null;

        var oldStock = product.Stock;
        product.Stock = stock;
        if (price.HasValue && price.Value >= 0)
        {
            product.Price = price.Value;
        }
        product.UpdatedAt = DateTime.UtcNow;

        await _productRepository.UpdateAsync(product);

        if (_logService != null)
        {
            await _logService.RecordAsync(
                "STOK_UBAH",
                "inventaris",
                product.Id,
                "Admin",
                $"Penyesuaian stok {product.Name}: {oldStock} → {stock}",
                stock - oldStock,
                null);
        }

        return product.ToDto();
    }

    public async Task<ProductDto?> AddStockAsync(string productId, int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Jumlah stok masuk harus lebih besar dari 0.");

        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null || !product.IsActive) return null;

        product.AddStock(quantity);
        await _productRepository.UpdateAsync(product);

        if (_logService != null)
        {
            await _logService.RecordAsync(
                "STOK_MASUK",
                "inventaris",
                product.Id,
                "Admin",
                $"Stok masuk {product.Name}: +{quantity} (Total stok: {product.Stock})",
                quantity,
                null);
        }

        return product.ToDto();
    }

    public async Task<IEnumerable<ProductDto>> GetLowStockProductsAsync(int threshold = 10)
    {
        var products = await _productRepository.FindAsync(p => p.Stock <= threshold && p.IsActive);
        return products.Select(p => p.ToDto());
    }

    private static string GenerateNextProductId(IEnumerable<Product> products)
    {
        var maxNumber = 0;
        foreach (var product in products)
        {
            var match = Regex.Match(product.Id, @"^p(\d+)$", RegexOptions.IgnoreCase);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var number) && number > maxNumber)
            {
                maxNumber = number;
            }
        }
        return $"p{maxNumber + 1:D2}";
    }

    private static string NormalizePet(string? pet)
    {
        var value = (pet ?? "kucing").Trim().ToLowerInvariant();
        return value is "kucing" or "anjing" or "burung" or "ikan" ? value : "kucing";
    }

    private static ProductCategory ParseCategory(string? category)
    {
        return (category ?? "makanan").Trim().ToLowerInvariant() switch
        {
            "makanan" => ProductCategory.Makanan,
            "camilan" => ProductCategory.Camilan,
            "mainan" => ProductCategory.Mainan,
            "perlengkapan" => ProductCategory.Perlengkapan,
            _ => ProductCategory.Makanan
        };
    }
}
