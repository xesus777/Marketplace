namespace MarketplaceApi.DTO;

public record UserRegisterRequest(
    string Login,
    string Password,
    string ConfirmPassword
);

public record UserLoginRequest(
    string Login,
    string Password
);

public record AuthResponse(
    string Token,
    int UserId,
    string Login,
    string Role
);

