namespace PharmacyApi.Dtos;

public record OrderItemDto(
    int MedicationId,
    string MedicationCode,
    string MedicationName,
    int Quantity
);
