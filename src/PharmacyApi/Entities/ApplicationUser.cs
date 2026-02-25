using Microsoft.AspNetCore.Identity;

namespace PharmacyApi.Entities;

public class ApplicationUser : IdentityUser
{
    public bool IsActive { get; set; } = true;
}
