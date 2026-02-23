using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Dtos;

public class CancelOrderRequestDto
{
    [MaxLength(500)]
    public string? CancelledReason { get; set; }
}
