namespace PharmacyApi.Dtos;

public record MedicationListItemDto(
    int Id,
    string Code,
    string Name,
    string? ImageUrl,
    int StockQuantity,
    int MinimumStockLevel
);
