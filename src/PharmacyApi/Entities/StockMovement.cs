using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Entities;

public class StockMovement
{
    public Guid Id { get; set; }
    public int MedicationId { get; set; }
    public StockMovementType Type { get; set; }
    public int Quantity { get; set; }
    public Guid? ReferenceId { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    [MaxLength(450)]
    public required string CreatedByUserId { get; set; }

    public Medication Medication { get; set; } = null!;
    public ApplicationUser? CreatedByUser { get; set; }
}
