namespace PharmacyApi.Dtos;

public record StorageTopMedicationDto(
    int MedicationId,
    string Name,
    string Code,
    int TotalQuantitySold
);
