namespace PharmacyApi.Dtos;

public record OrderDetailsItemDto(
    int MedicationId,
    string Name,
    string Code,
    int Quantity
);
