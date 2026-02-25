using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Dtos;

public class CreatePurchaseOrderItemRequestDto
{
    [Range(1, int.MaxValue)]
    public int MedicationId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}
