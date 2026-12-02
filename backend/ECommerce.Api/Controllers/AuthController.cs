using ECommerce.Api.Identity;
using ECommerce.Application.Messaging;
using ECommerce.Persistence.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;
namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController(IMediator mediator,
    SignInManager<AppUser> signIn, IConfiguration config) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.Succeeded ? Ok(result) : Unauthorized(result);
    }
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Unauthorized();
        var user = await mediator.Send(new CurrentUserQuery(id), HttpContext.RequestAborted);
        return user is null ? Unauthorized() : Ok(user);
    }
    [HttpGet("providers")]
    public IActionResult Providers() => Ok(new[] { "Google", "Facebook" }
        .Where(p => config.GetValue<bool>($"Authentication:{p}:Enabled")));
    [HttpGet("external/{provider}")]
    public IActionResult External(string provider)
    {
        if (provider is not ("Google" or "Facebook") || !config.GetValue<bool>($"Authentication:{provider}:Enabled"))
            return BadRequest(new { message = "Bu giriş sağlayıcısı etkin değil." });
        return Challenge(signIn.ConfigureExternalAuthenticationProperties(provider,
            Url.Action(nameof(ExternalCallback))!), provider);
    }
    [HttpGet("external-callback")]
    public async Task<IActionResult> ExternalCallback()
    {
        var frontend = config["Authentication:FrontendUrl"]!.TrimEnd('/');
        var info = await signIn.GetExternalLoginInfoAsync();
        if (info is null) return Redirect(frontend + "/login?externalError=true");
        var result = await mediator.Send(new ExternalLoginCommand(info.LoginProvider, info.ProviderKey,
            info.Principal.FindFirstValue(ClaimTypes.Email), info.Principal.FindFirstValue(ClaimTypes.Name)),
            HttpContext.RequestAborted);
        if (!result.Succeeded) return Redirect(frontend + "/login?externalError=true");
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        // Fragment tarayıcıda okunur, web sunucusu loglarına query olarak gitmez.
        return Redirect(frontend + "/auth/callback#token=" + Uri.EscapeDataString(result.AccessToken!));
    }
}
