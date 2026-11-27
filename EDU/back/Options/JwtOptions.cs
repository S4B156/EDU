using System.ComponentModel.DataAnnotations;

namespace EDU.Options;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required, MinLength(32)]
    public string Key { get; set; } = null!;

    [Range(1, 10080)]
    public int AccessTokenLifetimeMinutes { get; set; } = 480;
}
