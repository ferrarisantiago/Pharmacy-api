using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Entities;

public class Order
{
    public int Id { get; set; }

    [MaxLength(200)]
    public required string CustomerName { get; set; }

    [MaxLength(50)]
    public required string Status { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }

    public List<OrderItem> Items { get; set; } = [];
}
