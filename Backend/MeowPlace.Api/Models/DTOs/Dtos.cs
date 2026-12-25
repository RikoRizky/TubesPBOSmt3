using MeowPlace.Api.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace MeowPlace.Api.Models.DTOs;

public class ArtSpecDto
{
    public string Type { get; set; } = "bag";
    public string Palette { get; set; } = "orange";
}

public class ProductDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Pet { get; set; } = "kucing";
    public string Image { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? OldPrice { get; set; }
    public double Rating { get; set; }
    public int Reviews { get; set; }
    public string? Badge { get; set; }
    public ArtSpecDto Art { get; set; } = new();
    public string Tint { get; set; } = "#FFE9D6";
    public int Stock { get; set; }
}

public class OrderItemDto
{
    public string ProductId { get; set; } = string.Empty;
    public int Qty { get; set; }
    public ProductDto? Product { get; set; }
}

public class OrderDto
{
    public string Id { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Courier { get; set; } = string.Empty;
    public string? Resi { get; set; }
    public string Eta { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = "QRIS";
    public string? Notes { get; set; }
    public decimal Subtotal { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal Total { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
    public Dictionary<string, string> Timeline { get; set; } = new();
}

public class TrackOrderRequest
{
    public string OrderId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class CreateReviewDto
{
    public string ProductId { get; set; } = string.Empty;
    public string? OrderId { get; set; }
    public string CustomerName { get; set; } = "Pelanggan MeowPlace";
    public string Email { get; set; } = string.Empty;
    public int ProductRating { get; set; } = 5;
    public int ServiceRating { get; set; } = 5;
    public string? Comment { get; set; }
}

public class ReviewDto
{
    public int Id { get; set; }
    public string ProductId { get; set; } = string.Empty;
    public string? ProductName { get; set; }
    public string? OrderId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int ProductRating { get; set; }
    public int ServiceRating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CheckoutItemDto
{
    public string ProductId { get; set; } = string.Empty;
    public int Qty { get; set; }
}

public class CheckoutRequestDto
{
    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Courier { get; set; } = "Kurir MeowPlace (Same Day)";
    public string PaymentMethod { get; set; } = "QRIS";
    public string? Notes { get; set; }
    public bool UseMidtrans { get; set; } = false;
    public List<CheckoutItemDto> Items { get; set; } = new();
}

public class UpdateStockDto
{
    [Range(0, int.MaxValue)]
    public int Stock { get; set; }
    public decimal? Price { get; set; }
}

public class AddStockDto
{
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}

public class UpdateOrderStatusDto
{
    public OrderStatus Status { get; set; }
    public string? Resi { get; set; }
}

public class AdminSummaryDto
{
    public decimal TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public int TotalProducts { get; set; }
    public int LowStockProductsCount { get; set; }
    public double AverageProductRating { get; set; }
    public double AverageServiceRating { get; set; }
    public List<OrderDto> RecentOrders { get; set; } = new();
    public List<ReviewDto> RecentReviews { get; set; } = new();
}

public class NewsletterRequestDto
{
    public string Email { get; set; } = string.Empty;
}

public class LoginRequestDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class UpsertProductDto
{
    public string? Id { get; set; }
    [Required]
    public string Name { get; set; } = string.Empty;
    public string Pet { get; set; } = "kucing";
    public string Category { get; set; } = "makanan";
    [Range(0, double.MaxValue)]
    public decimal Price { get; set; }
    public decimal? OldPrice { get; set; }
    [Range(0, int.MaxValue)]
    public int Stock { get; set; }
    public string? Badge { get; set; }
    public string? Image { get; set; }
    public string? Tint { get; set; }
}

public class OperationalLogDto
{
    public int Id { get; set; }
    public string ActivityType { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ReferenceId { get; set; } = string.Empty;
    public string Actor { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int? QuantityDelta { get; set; }
    public decimal? Amount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class OrderReturnDto
{
    public int Id { get; set; }
    public string Ticket { get; set; } = string.Empty;
    public string OrderId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? RefundAccount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SubmitRefundAccountDto
{
    [Required]
    public string OrderId { get; set; } = string.Empty;
    [Required]
    public string Email { get; set; } = string.Empty;
    [Required]
    public string BankName { get; set; } = string.Empty;
    [Required]
    public string AccountNumber { get; set; } = string.Empty;
    [Required]
    public string AccountHolder { get; set; } = string.Empty;
}

public class UpdateReturnStatusDto
{
    [Required]
    public string Status { get; set; } = string.Empty;
}

public class OperationalReportDto
{
    public decimal TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public int OrdersDibayar { get; set; }
    public int OrdersDikemas { get; set; }
    public int OrdersDikirim { get; set; }
    public int OrdersSampai { get; set; }
    public int TotalProducts { get; set; }
    public int TotalStockUnits { get; set; }
    public int LowStockProductsCount { get; set; }
    public int TotalReturns { get; set; }
    public int TotalStockMovements { get; set; }
    public List<OperationalLogDto> Logs { get; set; } = new();
    public List<OrderReturnDto> Returns { get; set; } = new();
}
