using EDU.Models.Dtos;

namespace EDU.Services;

public enum RegisterStatus
{
    Created,
    EmailExists
}

public interface IAuthService
{
    Task<(RegisterStatus Status, Guid? Id)> RegisterAsync(RegisterRequest request);
    Task<TokenResponse?> LoginAsync(LoginRequest request);
    Task<TokenResponse?> RefreshAsync(string refreshToken);
    Task<bool> LogoutAsync(string refreshToken);
    Task<UserResponse?> GetCurrentUserAsync(Guid userId);
}