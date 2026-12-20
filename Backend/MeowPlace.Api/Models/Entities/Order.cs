using MeowPlace.Api.Models.Enums;

namespace MeowPlace.Api.Models.Entities;

public class Order : BaseEntity
{
    public string Id { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Courier { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = "QRIS";
    public string? Notes { get; set; }
    public string? Resi { get; set; }
    public string Eta { get; set; } = string.Empty;
    public OrderStatus Status { get; set; } = OrderStatus.Dibayar;

    public decimal Subtotal { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal Total { get; set; }

    public string TimelineJson { get; set; } = "{}";

    public virtual ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    public void UpdateStatus(OrderStatus newStatus, string? newResi = null)
    {
        if (Status == OrderStatus.Sampai && newStatus != OrderStatus.Sampai)
        {
            throw new InvalidOperationException("Pesanan yang sudah sampai tidak dapat diubah kembali.");
        }

        if (newStatus != Status)
        {
            var allowedNext = Status switch
            {
                OrderStatus.Dibuat => OrderStatus.Dibayar,
                OrderStatus.Dibayar => OrderStatus.Dikemas,
                OrderStatus.Dikemas => OrderStatus.Dikirim,
                OrderStatus.Dikirim => OrderStatus.Sampai,
                _ => Status
            };

            if (newStatus != allowedNext)
            {
                throw new InvalidOperationException(
                    $"Status harus berurutan step-by-step: dari '{Status}' hanya bisa lanjut ke '{allowedNext}'.");
            }
        }

        Status = newStatus;
        if (!string.IsNullOrWhiteSpace(newResi))
        {
            Resi = newResi.Trim();
        }
        UpdatedAt = DateTime.UtcNow;
    }
}
