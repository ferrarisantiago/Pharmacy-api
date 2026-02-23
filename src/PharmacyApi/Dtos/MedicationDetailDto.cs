namespace PharmacyApi.Dtos;

public record MedicationDetailDto(
    int Id,
    string Code,
    string Name,
    string Description,
    string Indications,
    string? ImageUrl,
    int StockQuantity,
    int MinimumStockLevel
);
