using Microsoft.EntityFrameworkCore;
using MeowPlace.Api.Data;
using MeowPlace.Api.Models.DTOs;
using MeowPlace.Api.Models.Enums;

namespace MeowPlace.Api.Services;

public interface IReportService
{
    Task<AdminSummaryDto> GetAdminSummaryAsync();
    Task<OperationalReportDto> GetOperationalReportAsync(string? category = null);
    Task<IEnumerable<OrderReturnDto>> GetReturnsAsync();
    Task<OrderReturnDto?> UpdateReturnStatusAsync(int id, string status);
}

public class ReportService : IReportService
{
    private readonly MeowPlaceDbContext _context;
    private readonly IOperationalLogService _logService;

    public ReportService(MeowPlaceDbContext context, IOperationalLogService logService)
    {
        _context = context;
        _logService = logService;
    }

    public async Task<AdminSummaryDto> GetAdminSummaryAsync()
    {
        var totalRevenue = await _context.Orders
            .Where(o => o.Status != OrderStatus.Dibuat)
            .SumAsync(o => o.Total);

        var totalOrders = await _context.Orders.CountAsync();
        var totalProducts = await _context.Products.CountAsync(p => p.IsActive);
        var lowStockCount = await _context.Products.CountAsync(p => p.Stock <= 10 && p.IsActive);

        var avgProductRating = await _context.Reviews.AnyAsync()
            ? await _context.Reviews.AverageAsync(r => r.ProductRating)
            : 5.0;

        var avgServiceRating = await _context.Reviews.AnyAsync()
            ? await _context.Reviews.AverageAsync(r => r.ServiceRating)
            : 5.0;

        var recentOrders = await _context.Orders
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .OrderByDescending(o => o.CreatedAt)
            .Take(5)
            .ToListAsync();

        var recentReviews = await _context.Reviews
            .Include(r => r.Product)
            .OrderByDescending(r => r.CreatedAt)
            .Take(5)
            .ToListAsync();

        return new AdminSummaryDto
        {
            TotalRevenue = totalRevenue,
            TotalOrders = totalOrders,
            TotalProducts = totalProducts,
            LowStockProductsCount = lowStockCount,
            AverageProductRating = Math.Round(avgProductRating, 1),
            AverageServiceRating = Math.Round(avgServiceRating, 1),
            RecentOrders = recentOrders.Select(o => o.ToDto()).ToList(),
            RecentReviews = recentReviews.Select(r => r.ToDto()).ToList()
        };
    }

    public async Task<OperationalReportDto> GetOperationalReportAsync(string? category = null)
    {
        var totalRevenue = await _context.Orders
            .Where(o => o.Status != OrderStatus.Dibuat)
            .SumAsync(o => o.Total);

        var orders = await _context.Orders.AsNoTracking().ToListAsync();
        var activeProducts = await _context.Products.AsNoTracking().Where(p => p.IsActive).ToListAsync();
        var totalReturns = await _context.OrderReturns.CountAsync();
        var totalStockMovements = await _context.OperationalLogs.CountAsync(l => l.Category == "inventaris");

        var logs = (await _logService.GetLogsAsync(category, 150)).ToList();
        var returns = (await GetReturnsAsync()).ToList();

        return new OperationalReportDto
        {
            TotalRevenue = totalRevenue,
            TotalOrders = orders.Count,
            OrdersDibayar = orders.Count(o => o.Status == OrderStatus.Dibayar),
            OrdersDikemas = orders.Count(o => o.Status == OrderStatus.Dikemas),
            OrdersDikirim = orders.Count(o => o.Status == OrderStatus.Dikirim),
            OrdersSampai = orders.Count(o => o.Status == OrderStatus.Sampai),
            TotalProducts = activeProducts.Count,
            TotalStockUnits = activeProducts.Sum(p => p.Stock),
            LowStockProductsCount = activeProducts.Count(p => p.Stock <= 10),
            TotalReturns = totalReturns,
            TotalStockMovements = totalStockMovements,
            Logs = logs,
            Returns = returns
        };
    }

    public async Task<IEnumerable<OrderReturnDto>> GetReturnsAsync()
    {
        var returns = await _context.OrderReturns
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return returns.Select(r => new OrderReturnDto
        {
            Id = r.Id,
            Ticket = r.Ticket,
            OrderId = r.OrderId,
            Email = r.Email,
            Reason = r.Reason.ToString(),
            Note = r.Note,
            Status = r.Status,
            RefundAccount = r.RefundAccount,
            CreatedAt = r.CreatedAt
        });
    }

    public async Task<OrderReturnDto?> UpdateReturnStatusAsync(int id, string status)
    {
        var ret = await _context.OrderReturns.FindAsync(id);
        if (ret == null) return null;

        var nextStatus = status.Trim();
        var current = ret.Status.Trim();

        if (!nextStatus.Equals(current, StringComparison.OrdinalIgnoreCase))
        {
            var isValidTransition = current switch
            {
                "Diajukan" => nextStatus == "Diproses",
                "Diproses" => nextStatus is "Disetujui" or "Ditolak",
                "Disetujui" => nextStatus == "Selesai",
                _ => false
            };

            if (!isValidTransition)
            {
                throw new InvalidOperationException(
                    $"Status retur harus berurutan (step-by-step): dari '{current}' tidak dapat diubah ke '{nextStatus}'.");
            }
        }

        ret.Status = nextStatus;
        ret.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _logService.RecordAsync(
            "RETUR_STATUS",
            "retur",
            ret.Ticket,
            "Admin",
            $"Status retur {ret.Ticket} (Pesanan {ret.OrderId}) diubah menjadi '{ret.Status}'");

        return new OrderReturnDto
        {
            Id = ret.Id,
            Ticket = ret.Ticket,
            OrderId = ret.OrderId,
            Email = ret.Email,
            Reason = ret.Reason.ToString(),
            Note = ret.Note,
            Status = ret.Status,
            RefundAccount = ret.RefundAccount,
            CreatedAt = ret.CreatedAt
        };
    }
}
