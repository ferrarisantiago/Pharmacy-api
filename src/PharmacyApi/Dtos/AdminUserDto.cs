namespace PharmacyApi.Dtos;

public record AdminUserDto(
    string Id,
    string Email,
    bool IsActive,
    IReadOnlyCollection<string> Roles
);
