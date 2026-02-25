namespace PharmacyApi.Entities;

public class PurchaseOrder
{
    public Guid Id { get; set; }
    public Guid SupplierId { get; set; }
    public DateTime CreatedAt { get; set; }
    public PurchaseOrderStatus Status { get; set; }
    public required string CreatedByUserId { get; set; }

    public Supplier Supplier { get; set; } = null!;
    public ApplicationUser? CreatedByUser { get; set; }
    public List<PurchaseOrderItem> Items { get; set; } = [];
}
