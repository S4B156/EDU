using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EDU.Data;
using EDU.Models;
using EDU.Models.Dtos;
using EDU.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EDU.Services;

public class AuthService(AppDbContext db, IOptions<JwtOptions> jwtOptions) : IAuthService
{
    private readonly JwtOptions _jwt = jwtOptions.Value;
    private TimeSpan AccessLifetime => TimeSpan.FromMinutes(_jwt.AccessTokenLifetimeMinutes);
    private TimeSpan RefreshLifetime => TimeSpan.FromDays(_jwt.RefreshTokenLifetimeDays);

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

    public async Task<TokenResponse?> LoginAsync(LoginRequest request)
    {
        var email = request.Email!.Trim().ToLowerInvariant();

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null || !user.VerifyPassword(request.Password!))
            return null;

        return await IssueTokensAsync(user);
    }

    public async Task<TokenResponse?> RefreshAsync(string refreshToken)
    {
        var session = await db.RefreshTokens.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Token == refreshToken);
        if (session == null)
            return null;

        var deleted = await db.RefreshTokens
            .Where(s => s.Token == refreshToken)
            .ExecuteDeleteAsync();
        if (deleted == 0 || session.ExpiresAt <= DateTime.UtcNow)
            return null;

        var user = await db.Users.FindAsync(session.UserId);
        if (user == null)
            return null;

        return await IssueTokensAsync(user);
    }

    public async Task<bool> LogoutAsync(string refreshToken)
    {
        var session = await db.RefreshTokens.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Token == refreshToken);
        if (session == null)
            return false;

        var deleted = await db.RefreshTokens
            .Where(s => s.Token == refreshToken)
            .ExecuteDeleteAsync();

        return deleted > 0 && session.ExpiresAt > DateTime.UtcNow;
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

    private async Task<TokenResponse> IssueTokensAsync(User user)
    {
        var now = DateTime.UtcNow;

        var refreshToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        db.RefreshTokens.Add(new RefreshToken
        {
            Token = refreshToken,
            UserId = user.Id,
            CreatedAt = now,
            ExpiresAt = now.Add(RefreshLifetime)
        });
        await db.SaveChangesAsync();

        return new TokenResponse
        {
            AccessToken = CreateAccessToken(user, now),
            RefreshToken = refreshToken
        };
    }

    private string CreateAccessToken(User user, DateTime now)
    {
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
            expires: now.Add(AccessLifetime),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}