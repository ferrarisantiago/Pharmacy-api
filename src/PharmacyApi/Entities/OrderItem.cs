namespace PharmacyApi.Entities;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int MedicationId { get; set; }

    public int Quantity { get; set; }
    public required string MedicationNameSnapshot { get; set; }
    public required string MedicationCodeSnapshot { get; set; }

    public Order Order { get; set; } = null!;

    public Medication Medication { get; set; } = null!;
}
