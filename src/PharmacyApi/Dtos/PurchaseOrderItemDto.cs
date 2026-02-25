namespace PharmacyApi.Dtos;

public record PurchaseOrderItemDto(
    Guid Id,
    int MedicationId,
    string MedicationCode,
    string MedicationName,
    int Quantity
);
