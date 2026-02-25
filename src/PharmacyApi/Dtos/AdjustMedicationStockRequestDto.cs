using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Dtos;

public class AdjustMedicationStockRequestDto
{
    [Range(-1000000, 1000000)]
    public int Quantity { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}
