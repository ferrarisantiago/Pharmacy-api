using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Dtos;

public class CreateOrderRequestDto
{
    [Required]
    [MaxLength(200)]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public List<CreateOrderItemRequestDto> Items { get; set; } = [];
}
