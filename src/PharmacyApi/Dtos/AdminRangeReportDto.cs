namespace PharmacyApi.Dtos;

public record AdminRangeReportDto(
    DateOnly From,
    DateOnly To,
    int DeliveredOrdersCount,
    int DeliveredItemsTotalQuantity,
    IReadOnlyCollection<StorageTopMedicationDto> TopMedications
);
