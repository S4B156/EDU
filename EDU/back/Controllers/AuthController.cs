using EDU.Extensions;
using EDU.Models.Dtos;
using EDU.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EDU.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var (status, id) = await auth.RegisterAsync(request);

        return status == RegisterStatus.EmailExists
            ? Conflict(new { error = "Пользователь с таким email уже существует" })
            : StatusCode(StatusCodes.Status201Created, new { id });
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var tokens = await auth.LoginAsync(request);

        return tokens == null
            ? Unauthorized(new { error = "Неверный email или пароль" })
            : Ok(tokens);
    }

    [HttpPost("refresh")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest? request)
    {
        if (string.IsNullOrWhiteSpace(request?.RefreshToken))
            return Unauthorized(new { error = "Refresh token обязателен" });

        var tokens = await auth.RefreshAsync(request.RefreshToken);
        return tokens == null
            ? Unauthorized(new { error = "Недействительный или просроченный refresh token" })
            : Ok(tokens);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest? request)
    {
        if (string.IsNullOrWhiteSpace(request?.RefreshToken))
            return Unauthorized(new { error = "Refresh token обязателен" });

        return await auth.LogoutAsync(request.RefreshToken)
            ? Ok()
            : Unauthorized(new { error = "Недействительный или просроченный refresh token" });
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        var me = await auth.GetCurrentUserAsync(User.GetUserId());
        return me == null ? Unauthorized() : Ok(me);
    }
}