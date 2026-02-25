using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Dtos;

public class UpsertSupplierRequestDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? ContactPerson { get; set; }

    [EmailAddress]
    [MaxLength(256)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }
}
