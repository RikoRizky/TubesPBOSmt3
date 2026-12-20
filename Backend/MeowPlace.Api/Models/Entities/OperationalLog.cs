namespace MeowPlace.Api.Models.Entities;

public class OperationalLog : BaseEntity
{
    public int Id { get; set; }
    public string ActivityType { get; set; } = string.Empty;
    public string Category { get; set; } = "umum";
    public string ReferenceId { get; set; } = string.Empty;
    public string Actor { get; set; } = "Sistem";
    public string Description { get; set; } = string.Empty;
    public int? QuantityDelta { get; set; }
    public decimal? Amount { get; set; }
}
