using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Entities;

public class Medication
{
    public int Id { get; set; }

    [MaxLength(50)]
    public required string Code { get; set; }

    [MaxLength(200)]
    public required string Name { get; set; }

    [MaxLength(1000)]
    public required string Description { get; set; }

    [MaxLength(1000)]
    public required string Indications { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public int StockQuantity { get; set; }
    public int MinimumStockLevel { get; set; } = 5;
    public bool IsDeleted { get; set; } = false;
    public Guid? SupplierId { get; set; }

    public List<OrderItem> OrderItems { get; set; } = [];
    public Supplier? Supplier { get; set; }
    public List<StockMovement> StockMovements { get; set; } = [];
}
