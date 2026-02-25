namespace PharmacyApi.Dtos;

public record AdminMedicationDto(
    int Id,
    string Code,
    string Name,
    string Description,
    string Indications,
    string? ImageUrl,
    int StockQuantity,
    int MinimumStockLevel,
    bool IsDeleted,
    Guid? SupplierId,
    string? SupplierName
);
