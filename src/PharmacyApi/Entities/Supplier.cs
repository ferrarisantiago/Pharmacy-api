using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Entities;

public class Supplier
{
    public Guid Id { get; set; }

    [MaxLength(200)]
    public required string Name { get; set; }

    [MaxLength(200)]
    public string? ContactPerson { get; set; }

    [MaxLength(256)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public List<Medication> Medications { get; set; } = [];
    public List<PurchaseOrder> PurchaseOrders { get; set; } = [];
}
