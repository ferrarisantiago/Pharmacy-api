namespace PharmacyApi.Dtos;

public record AuthLoginResponseDto(
    string Token,
    string Role,
    string Email
);
