namespace PharmacyApi.Dtos;

public record PurchaseOrderDto(
    Guid Id,
    Guid SupplierId,
    string SupplierName,
    DateTime CreatedAt,
    string Status,
    string CreatedByUser,
    IReadOnlyCollection<PurchaseOrderItemDto> Items
);
