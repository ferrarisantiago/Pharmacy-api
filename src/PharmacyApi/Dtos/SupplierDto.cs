namespace PharmacyApi.Dtos;

public record SupplierDto(
    Guid Id,
    string Name,
    string? ContactPerson,
    string? Email,
    string? Phone,
    bool IsActive,
    DateTime CreatedAt
);
