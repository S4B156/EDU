using System.ComponentModel.DataAnnotations;

namespace EDU.Options;

public class JwtOptions
{
    public const string SectionName = "Jwt";
    
    [Required, MinLength(32)]
    public string Key { get; set; } = string.Empty;
 
    [Range(1, int.MaxValue)]
    public int AccessTokenLifetimeMinutes { get; set; } = 1;
 
    [Range(1, int.MaxValue)]
    public int RefreshTokenLifetimeDays { get; set; } = 7;
}