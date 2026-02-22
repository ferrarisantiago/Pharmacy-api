namespace PharmacyApi.Dtos;

public record OrderDto(
    int Id,
    string CustomerName,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? DeliveredAtUtc,
    IReadOnlyCollection<OrderItemDto> Items
);
