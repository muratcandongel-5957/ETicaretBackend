using System.ComponentModel.DataAnnotations;
namespace ECommerce.Api.Identity;

public sealed class JwtOptions
{
    [Required] public string Issuer { get; set; } = "";
    [Required] public string Audience { get; set; } = "";
    [Range(1, 60)] public int AccessTokenMinutes { get; set; } = 15;
    [Range(1, 90)] public int RefreshTokenDays { get; set; } = 7;
    [Range(0, 120)] public int ClockSkewSeconds { get; set; } = 10;
}
