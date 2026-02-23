namespace PharmacyApi.Dtos;

public record StorageTodayReportDto(
    DateOnly Date,
    int DeliveredOrdersCount,
    int DeliveredItemsTotalQuantity,
    IReadOnlyCollection<StorageTopMedicationDto> TopMedications
);
