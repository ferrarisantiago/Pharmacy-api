using System.ComponentModel.DataAnnotations;

namespace PharmacyApi.Dtos;

public class AdminUpdateUserRoleRequestDto
{
    [Required]
    public string Role { get; set; } = string.Empty;
}
