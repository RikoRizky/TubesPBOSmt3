using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MeowPlace.Api.Data;
using MeowPlace.Api.Models.DTOs;
using MeowPlace.Api.Models.Entities;
using MeowPlace.Api.Models.Enums;
using MeowPlace.Api.Repositories;
using MeowPlace.Api.Services;

namespace MeowPlace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReturnsController : ControllerBase
{
    private readonly IOrderRepository _orderRepository;
    private readonly MeowPlaceDbContext _context;
    private readonly IOperationalLogService _logService;

    public ReturnsController(
        IOrderRepository orderRepository,
        MeowPlaceDbContext context,
        IOperationalLogService logService)
    {
        _orderRepository = orderRepository;
        _context = context;
        _logService = logService;
    }

    [HttpPost]
    public async Task<IActionResult> RequestReturn(
        [FromForm] string orderId,
        [FromForm] string email,
        [FromForm] string reason,
        [FromForm] string? note = null,
        IFormFile? photo = null)
    {
        var order = await _orderRepository.FindByIdAndEmailAsync(orderId.Trim(), email.Trim());
        if (order == null)
        {
            return NotFound(new { message = "Pesanan tidak ditemukan." });
        }

        // Syarat retur: pesanan harus sudah sampai
        if (order.Status != OrderStatus.Sampai)
        {
            string statusStr = order.Status switch
            {
                OrderStatus.Dibuat => "dibuat",
                OrderStatus.Dibayar => "dibayar",
                OrderStatus.Dikemas => "dikemas",
                OrderStatus.Dikirim => "dikirim",
                _ => "proses"
            };
            return Conflict(new { status = statusStr });
        }

        // Cegah pengajuan ganda untuk pesanan yang sama
        var existingReturn = await _context.OrderReturns
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(r => r.OrderId == order.Id);
        if (existingReturn != null)
        {
            return Conflict(new
            {
                error = "already_requested",
                ticket = existingReturn.Ticket,
                returnStatus = existingReturn.Status,
                createdAt = existingReturn.CreatedAt
            });
        }

        ReturnReason returnReason = reason.ToLower() switch
        {
            "doyan" => ReturnReason.TidakDoyan,
            "rusak" => ReturnReason.Rusak,
            "salah" => ReturnReason.SalahKirim,
            _ => ReturnReason.Lainnya
        };

        var ticket = $"RET-{DateTime.UtcNow:yyMMdd}{Random.Shared.Next(1000, 9999)}";

        var orderReturn = new OrderReturn
        {
            Ticket = ticket,
            OrderId = order.Id,
            Email = order.Email,
            Reason = returnReason,
            Note = note ?? string.Empty
        };

        _context.OrderReturns.Add(orderReturn);
        await _context.SaveChangesAsync();

        await _logService.RecordAsync(
            "RETUR_MASUK",
            "retur",
            ticket,
            order.CustomerName,
            $"Pengajuan retur {ticket} untuk pesanan {order.Id} (Alasan: {returnReason})",
            null,
            order.Total);

        return Ok(new { ticket });
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetReturnStatus([FromQuery] string orderId, [FromQuery] string email)
    {
        if (string.IsNullOrWhiteSpace(orderId) || string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new { message = "Nomor pesanan dan email wajib diisi." });
        }

        var order = await _orderRepository.FindByIdAndEmailAsync(orderId.Trim(), email.Trim());
        if (order == null)
        {
            return NotFound(new { message = "Pesanan tidak ditemukan untuk email tersebut." });
        }

        var existingReturn = await _context.OrderReturns
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(r => r.OrderId == order.Id);

        if (existingReturn == null)
        {
            return NotFound(new { message = $"Belum ada pengajuan pengembalian untuk pesanan {order.Id}." });
        }

        return Ok(new
        {
            ticket = existingReturn.Ticket,
            orderId = existingReturn.OrderId,
            email = existingReturn.Email,
            reason = existingReturn.Reason.ToString(),
            note = existingReturn.Note,
            status = existingReturn.Status,
            refundAccount = existingReturn.RefundAccount,
            createdAt = existingReturn.CreatedAt,
            updatedAt = existingReturn.UpdatedAt
        });
    }

    [HttpPost("refund-account")]
    public async Task<IActionResult> SubmitRefundAccount([FromBody] SubmitRefundAccountDto dto)
    {
        var order = await _orderRepository.FindByIdAndEmailAsync(dto.OrderId.Trim(), dto.Email.Trim());
        if (order == null)
        {
            return NotFound(new { message = "Pesanan tidak ditemukan untuk email tersebut." });
        }

        var ret = await _context.OrderReturns
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(r => r.OrderId == order.Id);

        if (ret == null)
        {
            return NotFound(new { message = "Pengajuan retur tidak ditemukan." });
        }

        if (!ret.Status.Equals("Disetujui", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "Rekening pengembalian dana hanya bisa diisi saat status retur Disetujui." });
        }

        ret.RefundAccount = $"{dto.BankName.Trim()} · {dto.AccountNumber.Trim()} (a.n. {dto.AccountHolder.Trim()})";
        ret.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _logService.RecordAsync(
            "RETUR_REKENING",
            "retur",
            ret.Ticket,
            order.CustomerName,
            $"Pelanggan mengisi rekening refund untuk {ret.Ticket}: {ret.RefundAccount}");

        return Ok(new { refundAccount = ret.RefundAccount });
    }
}
