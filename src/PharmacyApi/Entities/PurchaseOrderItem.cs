namespace PharmacyApi.Entities;

public class PurchaseOrderItem
{
    public Guid Id { get; set; }
    public Guid PurchaseOrderId { get; set; }
    public int MedicationId { get; set; }
    public int Quantity { get; set; }

    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public Medication Medication { get; set; } = null!;
}
