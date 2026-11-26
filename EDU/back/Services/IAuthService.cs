using EDU.Models.Dtos;
using EDU.Models.Enums;

namespace EDU.Services;

public interface IAuthService
{
    Task<(RegisterStatus Status, Guid? Id)> RegisterAsync(RegisterRequest r);
    Task<string?> LoginAsync(LoginRequest r);
    Task<UserResponse?> GetCurrentUserAsync(Guid userId);
}