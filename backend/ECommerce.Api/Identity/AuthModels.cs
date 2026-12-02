using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ECommerce.Application.Messaging;
namespace ECommerce.Api.Identity;

public sealed record RegisterCommand(
    [Required, EmailAddress, MaxLength(254)] string Email,
    [Required, StringLength(100, MinimumLength = 10)] string Password,
    [Required, StringLength(100, MinimumLength = 2)] string FullName) : ICommand<AuthResult>;
public sealed record LoginCommand(
    [Required, EmailAddress] string Email, [Required] string Password) : ICommand<AuthResult>;
public sealed record UserResponse(Guid Id, string Email, string FullName, string[] Roles);
public sealed record AuthResult(bool Succeeded, string? AccessToken, DateTime? ExpiresAt,
    UserResponse? User, string[] Errors,
    [property: JsonIgnore] string? RefreshToken = null,
    [property: JsonIgnore] DateTime? RefreshExpiresAt = null);
