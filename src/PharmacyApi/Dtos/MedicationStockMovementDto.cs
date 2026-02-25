namespace PharmacyApi.Dtos;

public record MedicationStockMovementDto(
    Guid Id,
    DateTime CreatedAt,
    string Type,
    int Quantity,
    string CreatedByUser,
    string? Notes
);
