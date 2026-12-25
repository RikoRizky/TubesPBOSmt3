using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MeowPlace.Api.Data;
using MeowPlace.Api.Models.DTOs;
using MeowPlace.Api.Models.Enums;
using MeowPlace.Api.Services;

namespace MeowPlace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IMidtransService _midtransService;
    private readonly MeowPlaceDbContext _context;

    public OrdersController(IOrderService orderService, IMidtransService midtransService, MeowPlaceDbContext context)
    {
        _orderService = orderService;
        _midtransService = midtransService;
        _context = context;
    }

    [HttpGet("midtrans-config")]
    public IActionResult GetMidtransConfig()
    {
        return Ok(new
        {
            enabled = _midtransService.IsConfigured,
            isProduction = _midtransService.IsProduction,
            clientKey = _midtransService.IsConfigured ? _midtransService.ClientKey : string.Empty,
            snapJsUrl = _midtransService.SnapJsUrl
        });
    }

    [HttpPost("track")]
    public async Task<ActionResult<OrderDto>> TrackOrder([FromBody] TrackOrderRequest request)
    {
        var order = await _orderService.TrackOrderAsync(request.OrderId, request.Email);
        if (order == null)
        {
            return NotFound(new { message = "Pesanan tidak ditemukan dengan nomor dan email tersebut." });
        }
        return Ok(order);
    }

    [HttpPost("checkout")]
    public async Task<ActionResult<OrderDto>> Checkout([FromBody] CheckoutRequestDto request)
    {
        try
        {
            var order = await _orderService.CreateOrderAsync(request);
            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("history")]
    public async Task<ActionResult<IEnumerable<OrderDto>>> GetHistory([FromQuery] string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new { message = "Parameter email wajib diisi." });
        }
        var orders = await _orderService.GetHistoryByEmailAsync(email);
        return Ok(orders);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderDto>> GetById(string id)
    {
        var order = await _orderService.GetOrderByIdAsync(id);
        if (order == null)
        {
            return NotFound(new { message = $"Pesanan {id} tidak ditemukan." });
        }
        return Ok(order);
    }

    [HttpPost("{id}/snap-token")]
    public async Task<IActionResult> CreateSnapToken(string id, [FromQuery] string? finishUrl = null)
    {
        if (!_midtransService.IsConfigured)
        {
            return BadRequest(new { message = "Midtrans belum dikonfigurasi di appsettings.json." });
        }

        var order = await _orderService.GetOrderByIdAsync(id);
        if (order == null)
        {
            return NotFound(new { message = $"Pesanan {id} tidak ditemukan." });
        }

        try
        {
            var snap = await _midtransService.CreateSnapTokenAsync(order, finishUrl);
            return Ok(new { token = snap.Token, redirectUrl = snap.RedirectUrl });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id}/confirm-payment")]
    public async Task<ActionResult<OrderDto>> ConfirmPayment(string id)
    {
        var existing = await _orderService.GetOrderByIdAsync(id);
        if (existing == null)
        {
            return NotFound(new { message = $"Pesanan {id} tidak ditemukan." });
        }

        if (!existing.Status.Equals("dibuat", StringComparison.OrdinalIgnoreCase))
        {
            return Ok(existing);
        }

        var updated = await _orderService.UpdateOrderStatusAsync(id, OrderStatus.Dibayar, existing.Resi);
        return Ok(updated);
    }

    [HttpGet("{id}/payment-status")]
    public async Task<IActionResult> GetPaymentStatus(string id)
    {
        var order = await _orderService.GetOrderByIdAsync(id);
        if (order == null)
        {
            return NotFound(new { message = $"Pesanan {id} tidak ditemukan." });
        }

        string? midtransStatus = null;
        if (order.Status.Equals("dibuat", StringComparison.OrdinalIgnoreCase) && _midtransService.IsConfigured)
        {
            var result = await _midtransService.GetTransactionStatusAsync(order.Id);
            midtransStatus = result?.TransactionStatus;

            if (!string.IsNullOrWhiteSpace(result?.PaymentMethodLabel))
            {
                var entity = await _context.Orders.FindAsync(order.Id);
                if (entity != null && entity.PaymentMethod != result.PaymentMethodLabel)
                {
                    entity.PaymentMethod = result.PaymentMethodLabel;
                    await _context.SaveChangesAsync();
                    order.PaymentMethod = result.PaymentMethodLabel;
                }
            }

            if (midtransStatus is "settlement" or "capture")
            {
                order = await _orderService.UpdateOrderStatusAsync(order.Id, OrderStatus.Dibayar, order.Resi) ?? order;
            }
        }

        var paid = !order.Status.Equals("dibuat", StringComparison.OrdinalIgnoreCase);
        return Ok(new { paid, midtransStatus, order });
    }

    [HttpPost("midtrans-notification")]
    public async Task<IActionResult> MidtransNotification([FromBody] JsonElement payload)
    {
        var orderId = payload.TryGetProperty("order_id", out var oProp) ? oProp.GetString() : null;
        var statusCode = payload.TryGetProperty("status_code", out var scProp) ? scProp.GetString() : null;
        var grossAmount = payload.TryGetProperty("gross_amount", out var gaProp) ? gaProp.GetString() : null;
        var signatureKey = payload.TryGetProperty("signature_key", out var sigProp) ? sigProp.GetString() : null;
        var txStatus = payload.TryGetProperty("transaction_status", out var tsProp) ? tsProp.GetString() : null;
        var fraudStatus = payload.TryGetProperty("fraud_status", out var fsProp) ? fsProp.GetString() : null;

        if (string.IsNullOrWhiteSpace(orderId) || string.IsNullOrWhiteSpace(statusCode) ||
            string.IsNullOrWhiteSpace(grossAmount) || string.IsNullOrWhiteSpace(signatureKey))
        {
            return BadRequest(new { message = "Payload notifikasi Midtrans tidak lengkap." });
        }

        if (!_midtransService.VerifySignature(orderId, statusCode, grossAmount, signatureKey))
        {
            return Unauthorized(new { message = "Signature Midtrans tidak valid." });
        }

        var isPaid = txStatus == "settlement" ||
                     (txStatus == "capture" && (string.IsNullOrEmpty(fraudStatus) || fraudStatus == "accept"));

        if (isPaid)
        {
            var existing = await _orderService.GetOrderByIdAsync(orderId);
            if (existing != null && existing.Status.Equals("dibuat", StringComparison.OrdinalIgnoreCase))
            {
                await _orderService.UpdateOrderStatusAsync(orderId, OrderStatus.Dibayar, existing.Resi);
            }
        }

        return Ok(new { received = true });
    }
}
