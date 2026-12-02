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
    SignInManager<AppUser> signIn, IConfiguration config, IWebHostEnvironment environment) : ControllerBase
{
    private const string RefreshCookie = "ecommerce.refresh";
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordCommand command, CancellationToken ct)
    {
        await mediator.Send(command, ct);
        return Accepted();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordCommand command, CancellationToken ct)
    {
        var errors = await mediator.Send(command, ct);
        if (errors.Length != 0) return BadRequest(new { errors });
        Response.Cookies.Delete(RefreshCookie, CookieOptions());
        return NoContent();
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        if (result.Succeeded) SetRefreshCookie(result);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        if (result.Succeeded) SetRefreshCookie(result);
        return result.Succeeded ? Ok(result) : Unauthorized(result);
    }
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        if (!TrustedOrigin()) return StatusCode(403);
        var result = await mediator.Send(new RefreshSessionCommand(Request.Cookies[RefreshCookie] ?? ""), ct);
        if (!result.Succeeded)
        {
            Response.Cookies.Delete(RefreshCookie, CookieOptions());
            return Unauthorized(result);
        }
        SetRefreshCookie(result);
        return Ok(result);
    }
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        if (!TrustedOrigin()) return StatusCode(403);
        await mediator.Send(new LogoutCommand(Request.Cookies[RefreshCookie]), ct);
        Response.Cookies.Delete(RefreshCookie, CookieOptions());
        return NoContent();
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
        SetRefreshCookie(result);
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        // Fragment tarayıcıda okunur, web sunucusu loglarına query olarak gitmez.
        return Redirect(frontend + "/auth/callback#token=" + Uri.EscapeDataString(result.AccessToken!));
    }
    private CookieOptions CookieOptions() => new() {
        HttpOnly = true, Secure = Request.IsHttps || !environment.IsDevelopment(),
        SameSite = SameSiteMode.Strict, Path = "/api/auth", IsEssential = true
    };
    private void SetRefreshCookie(AuthResult result)
    {
        Response.Headers.CacheControl = "no-store";
        var options = CookieOptions();
        options.Expires = result.RefreshExpiresAt;
        Response.Cookies.Append(RefreshCookie, result.RefreshToken!, options);
    }
    private bool TrustedOrigin()
    {
        var origin = Request.Headers.Origin.ToString().TrimEnd('/');
        if (string.IsNullOrEmpty(origin))
            return !string.Equals(Request.Headers["Sec-Fetch-Site"], "cross-site", StringComparison.OrdinalIgnoreCase);
        var allowed = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        return allowed.Append(config["Authentication:FrontendUrl"] ?? "")
            .Append(Request.Scheme + "://" + Request.Host)
            .Any(value => string.Equals(value.TrimEnd('/'), origin, StringComparison.OrdinalIgnoreCase));
    }
}
