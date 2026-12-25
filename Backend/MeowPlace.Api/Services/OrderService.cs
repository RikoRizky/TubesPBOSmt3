using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MeowPlace.Api.Data;
using MeowPlace.Api.Models.DTOs;
using MeowPlace.Api.Models.Entities;
using MeowPlace.Api.Models.Enums;
using MeowPlace.Api.Repositories;

namespace MeowPlace.Api.Services;

public interface IOrderService
{
    Task<OrderDto?> TrackOrderAsync(string orderId, string email);
    Task<OrderDto> CreateOrderAsync(CheckoutRequestDto request);
    Task<OrderDto?> UpdateOrderStatusAsync(string orderId, OrderStatus status, string? resi);
    Task<IEnumerable<OrderDto>> GetAllOrdersAsync();
    Task<IEnumerable<OrderDto>> GetHistoryByEmailAsync(string email);
    Task<OrderDto?> GetOrderByIdAsync(string id);
}

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly MeowPlaceDbContext _context;
    private readonly IOperationalLogService? _logService;

    public OrderService(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        MeowPlaceDbContext context,
        IOperationalLogService? logService = null)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _context = context;
        _logService = logService;
    }

    public async Task<OrderDto?> TrackOrderAsync(string orderId, string email)
    {
        var cleanId = orderId.Trim();
        var cleanEmail = email.Trim();
        var order = await _orderRepository.FindByIdAndEmailAsync(cleanId, cleanEmail);
        return order?.ToDto();
    }

    public async Task<OrderDto> CreateOrderAsync(CheckoutRequestDto request)
    {
        if (request.Items == null || !request.Items.Any())
        {
            throw new ArgumentException("Pesanan harus memiliki minimal satu item.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var orderId = $"MP-{DateTime.UtcNow:yyMMdd}{Random.Shared.Next(100, 999)}";
            decimal subtotal = 0;
            var orderItems = new List<OrderItem>();

            foreach (var item in request.Items)
            {
                if (item.Qty <= 0)
                {
                    throw new ArgumentException($"Jumlah produk {item.ProductId} harus lebih besar dari 0.");
                }

                var product = await _productRepository.GetByIdAsync(item.ProductId);
                if (product == null)
                {
                    throw new InvalidOperationException($"Produk dengan ID {item.ProductId} tidak ditemukan.");
                }
                if (product.Stock < item.Qty)
                {
                    throw new InvalidOperationException(
                        $"Stok produk {product.Id} tidak mencukupi (tersedia: {product.Stock}, diminta: {item.Qty}).");
                }

                var changed = await _context.Products
                    .Where(p => p.Id == item.ProductId && p.Stock >= item.Qty)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(p => p.Stock, p => p.Stock - item.Qty)
                        .SetProperty(p => p.UpdatedAt, DateTime.UtcNow));

                if (changed != 1)
                {
                    var available = await _context.Products
                        .AsNoTracking()
                        .Where(p => p.Id == item.ProductId)
                        .Select(p => (int?)p.Stock)
                        .SingleOrDefaultAsync();
                    throw new InvalidOperationException(
                        $"Stok produk {item.ProductId} tidak mencukupi (tersedia: {available ?? 0}, diminta: {item.Qty}).");
                }

                product.ReduceStock(item.Qty);
                var itemSubtotal = product.Price * item.Qty;
                subtotal += itemSubtotal;

                orderItems.Add(new OrderItem
                {
                    OrderId = orderId,
                    ProductId = product.Id,
                    Qty = item.Qty,
                    UnitPrice = product.Price,
                    Product = product
                });
            }

            decimal shippingFee = subtotal >= 200000 ? 0 : 15000;
            decimal total = subtotal + shippingFee;

            var timeline = new Dictionary<string, string>
            {
                ["dibuat"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:sszzz")
            };
            if (!request.UseMidtrans)
            {
                timeline["dibayar"] = DateTime.UtcNow.AddMinutes(2).ToString("yyyy-MM-ddTHH:mm:sszzz");
            }

            var order = new Order
            {
                Id = orderId,
                CustomerName = string.IsNullOrWhiteSpace(request.CustomerName) ? "Pelanggan MeowPlace" : request.CustomerName.Trim(),
                Phone = string.IsNullOrWhiteSpace(request.Phone) ? "-" : request.Phone.Trim(),
                Email = request.Email.Trim(),
                Address = request.Address.Trim(),
                Courier = string.IsNullOrWhiteSpace(request.Courier) ? "Kurir MeowPlace (Same Day)" : request.Courier.Trim(),
                PaymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "QRIS" : request.PaymentMethod.Trim(),
                Notes = request.Notes,
                Eta = DateTime.UtcNow.AddDays(2).ToString("dddd, d MMM yyyy"),
                Status = request.UseMidtrans ? OrderStatus.Dibuat : OrderStatus.Dibayar,
                Subtotal = subtotal,
                ShippingFee = shippingFee,
                Total = total,
                TimelineJson = JsonSerializer.Serialize(timeline),
                Items = orderItems
            };

            await _orderRepository.AddAsync(order);
            await transaction.CommitAsync();

            if (_logService != null)
            {
                var totalQty = orderItems.Sum(i => i.Qty);
                await _logService.RecordAsync(
                    "PESANAN_BARU",
                    "pesanan",
                    order.Id,
                    order.CustomerName,
                    $"Pesanan baru {order.Id} ({totalQty} item, {order.Courier})",
                    -totalQty,
                    order.Total);
            }

            return order.ToDto();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<OrderDto?> UpdateOrderStatusAsync(string orderId, OrderStatus status, string? resi)
    {
        var order = await _orderRepository.GetOrderWithItemsAsync(orderId);
        if (order == null) return null;

        order.UpdateStatus(status, resi);

        // Update timeline status
        Dictionary<string, string> timeline = new();
        try
        {
            if (!string.IsNullOrWhiteSpace(order.TimelineJson))
            {
                timeline = JsonSerializer.Deserialize<Dictionary<string, string>>(order.TimelineJson) ?? new();
            }
        }
        catch { }

        string statusKey = status switch
        {
            OrderStatus.Dibuat => "dibuat",
            OrderStatus.Dibayar => "dibayar",
            OrderStatus.Dikemas => "dikemas",
            OrderStatus.Dikirim => "dikirim",
            OrderStatus.Sampai => "sampai",
            _ => "proses"
        };

        timeline[statusKey] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:sszzz");
        order.TimelineJson = JsonSerializer.Serialize(timeline);

        await _orderRepository.UpdateAsync(order);

        if (_logService != null)
        {
            var resiInfo = string.IsNullOrWhiteSpace(order.Resi) ? string.Empty : $" (Resi: {order.Resi})";
            await _logService.RecordAsync(
                "PESANAN_STATUS",
                "pesanan",
                order.Id,
                "Admin",
                $"Status pesanan {order.Id} diubah menjadi '{statusKey}'{resiInfo}",
                null,
                order.Total);
        }

        return order.ToDto();
    }

    public async Task<IEnumerable<OrderDto>> GetAllOrdersAsync()
    {
        var orders = await _orderRepository.GetAllOrdersWithItemsAsync();
        return orders.Select(o => o.ToDto());
    }

    public async Task<IEnumerable<OrderDto>> GetHistoryByEmailAsync(string email)
    {
        var orders = await _orderRepository.GetOrdersByEmailAsync(email);
        return orders.Select(o => o.ToDto());
    }

    public async Task<OrderDto?> GetOrderByIdAsync(string id)
    {
        var order = await _orderRepository.GetOrderWithItemsAsync(id);
        return order?.ToDto();
    }
}
