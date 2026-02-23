using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Dtos;

public class CreateOrderRequestDto
{
    [MaxLength(200)]
    public string? CustomerName { get; set; }

    [Required]
    [MinLength(1)]
    public List<CreateOrderItemRequestDto> Items { get; set; } = [];
}
