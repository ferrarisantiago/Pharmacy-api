using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Entities;

public class Order
{
    public int Id { get; set; }

    [MaxLength(200)]
    public required string CustomerName { get; set; }
    public OrderStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    [MaxLength(500)]
    public string? CancelledReason { get; set; }

    public List<OrderItem> Items { get; set; } = [];
}
