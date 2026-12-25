using Microsoft.AspNetCore.Mvc;
using MeowPlace.Api.Models.DTOs;
using MeowPlace.Api.Services;

namespace MeowPlace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly IInventoryService _inventoryService;
    private readonly IOrderService _orderService;
    private readonly IReviewService _reviewService;
    private readonly IWebHostEnvironment _env;

    public AdminController(
        IReportService reportService,
        IInventoryService inventoryService,
        IOrderService orderService,
        IReviewService reviewService,
        IWebHostEnvironment env)
    {
        _reportService = reportService;
        _inventoryService = inventoryService;
        _orderService = orderService;
        _reviewService = reviewService;
        _env = env;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<AdminSummaryDto>> GetSummary()
    {
        var summary = await _reportService.GetAdminSummaryAsync();
        return Ok(summary);
    }

    [HttpGet("inventory")]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetInventory()
    {
        var inventory = await _inventoryService.GetInventoryListAsync();
        return Ok(inventory);
    }

    [HttpPost("products")]
    public async Task<ActionResult<ProductDto>> CreateProduct([FromBody] UpsertProductDto dto)
    {
        try
        {
            var created = await _inventoryService.CreateProductAsync(dto);
            return CreatedAtAction(nameof(GetInventory), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("products/{id}")]
    public async Task<ActionResult<ProductDto>> UpdateProduct(string id, [FromBody] UpsertProductDto dto)
    {
        try
        {
            var updated = await _inventoryService.UpdateProductAsync(id, dto);
            if (updated == null) return NotFound(new { message = $"Produk {id} tidak ditemukan." });
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("products/{id}")]
    public async Task<IActionResult> DeleteProduct(string id)
    {
        var deleted = await _inventoryService.DeleteProductAsync(id);
        if (!deleted) return NotFound(new { message = $"Produk {id} tidak ditemukan." });
        return Ok(new { message = $"Produk {id} berhasil dihapus." });
    }

    [HttpPost("products/upload-image")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadProductImage([FromForm] IFormFile? file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "File gambar wajib dipilih." });
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        if (!allowed.Contains(ext))
        {
            return BadRequest(new { message = "Format gambar harus JPG, PNG, WEBP, atau GIF." });
        }

        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var uploadDir = Path.Combine(webRoot, "uploads", "products");
        Directory.CreateDirectory(uploadDir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var filePath = Path.Combine(uploadDir, fileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var imageUrl = $"{Request.Scheme}://{Request.Host}/uploads/products/{fileName}";
        return Ok(new { imageUrl });
    }

    [HttpPut("inventory/{id}")]
    public async Task<ActionResult<ProductDto>> UpdateInventory(string id, [FromBody] UpdateStockDto dto)
    {
        var updated = await _inventoryService.UpdateStockAsync(id, dto.Stock, dto.Price);
        if (updated == null) return NotFound(new { message = $"Produk {id} tidak ditemukan." });
        return Ok(updated);
    }

    [HttpPost("inventory/{id}/add-stock")]
    public async Task<ActionResult<ProductDto>> AddInventoryStock(string id, [FromBody] AddStockDto dto)
    {
        var updated = await _inventoryService.AddStockAsync(id, dto.Quantity);
        if (updated == null) return NotFound(new { message = $"Produk {id} tidak ditemukan." });
        return Ok(updated);
    }

    [HttpGet("orders")]
    public async Task<ActionResult<IEnumerable<OrderDto>>> GetOrders()
    {
        var orders = await _orderService.GetAllOrdersAsync();
        return Ok(orders);
    }

    [HttpPut("orders/{id}/status")]
    public async Task<ActionResult<OrderDto>> UpdateOrderStatus(string id, [FromBody] UpdateOrderStatusDto dto)
    {
        try
        {
            var updated = await _orderService.UpdateOrderStatusAsync(id, dto.Status, dto.Resi);
            if (updated == null) return NotFound(new { message = $"Pesanan {id} tidak ditemukan." });
            return Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("reviews")]
    public async Task<ActionResult<IEnumerable<ReviewDto>>> GetReviews()
    {
        var reviews = await _reviewService.GetAllReviewsAsync();
        return Ok(reviews);
    }

    [HttpGet("operational-reports")]
    public async Task<ActionResult<OperationalReportDto>> GetOperationalReports([FromQuery] string? category = null)
    {
        var report = await _reportService.GetOperationalReportAsync(category);
        return Ok(report);
    }

    [HttpGet("returns")]
    public async Task<ActionResult<IEnumerable<OrderReturnDto>>> GetReturns()
    {
        var returns = await _reportService.GetReturnsAsync();
        return Ok(returns);
    }

    [HttpPut("returns/{id:int}/status")]
    public async Task<ActionResult<OrderReturnDto>> UpdateReturnStatus(int id, [FromBody] UpdateReturnStatusDto dto)
    {
        try
        {
            var updated = await _reportService.UpdateReturnStatusAsync(id, dto.Status);
            if (updated == null) return NotFound(new { message = $"Tiket retur #{id} tidak ditemukan." });
            return Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
