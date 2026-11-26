using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EDU.Data;
using EDU.Models;
using EDU.Models.Dtos;
using EDU.Models.Enums;
using EDU.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EDU.Services;

public class AuthService(AppDbContext db, IOptions<JwtOptions> jwtOptions) : IAuthService
{
    private readonly JwtOptions _jwt = jwtOptions.Value;

    public async Task<(RegisterStatus Status, Guid? Id)> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email!.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email))
            return (RegisterStatus.EmailExists, null);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = request.Name!.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            RegisteredAt = DateTime.UtcNow
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return (RegisterStatus.Created, user.Id);
    }

    public async Task<string?> LoginAsync(LoginRequest request)
    {
        var email = request.Email!.Trim().ToLowerInvariant();

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null || !user.VerifyPassword(request.Password!))
            return null;

        return CreateToken(user);
    }

    public async Task<UserResponse?> GetCurrentUserAsync(Guid userId)
    {
        var user = await db.Users.FindAsync(userId);
        if (user == null)
            return null;

        return new UserResponse
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            RegisteredAt = user.RegisteredAt
        };
    }

    private string CreateToken(User user)
    {
        var now = DateTime.UtcNow;

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim("name", user.Name)
        };

        var token = new JwtSecurityToken(
            claims: claims,
            notBefore: now,
            expires: now.AddMinutes(_jwt.AccessTokenLifetimeMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}