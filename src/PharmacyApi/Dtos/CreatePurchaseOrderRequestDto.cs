using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Dtos;

public class CreatePurchaseOrderRequestDto
{
    [Required]
    public Guid SupplierId { get; set; }

    [Required]
    public List<CreatePurchaseOrderItemRequestDto> Items { get; set; } = [];
}
