namespace PharmacyApi.Dtos;

public record OrderSummaryDto(
    int Id,
    string CustomerName,
    string Status,
    DateTime CreatedAt,
    DateTime? DeliveredAt,
    DateTime? CancelledAt,
    int TotalItems,
    int TotalQuantity
);
