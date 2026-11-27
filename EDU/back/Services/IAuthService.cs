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
    Task<string?> LoginAsync(LoginRequest request);
    Task<UserResponse?> GetCurrentUserAsync(Guid userId);
}
