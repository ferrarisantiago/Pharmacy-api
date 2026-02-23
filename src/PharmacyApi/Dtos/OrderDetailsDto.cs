namespace PharmacyApi.Dtos;

public record OrderDetailsDto(
    int Id,
    string CustomerName,
    string Status,
    DateTime CreatedAt,
    DateTime? DeliveredAt,
    DateTime? CancelledAt,
    string? CancelledReason,
    IReadOnlyCollection<OrderDetailsItemDto> Items
);
