using System.ComponentModel.DataAnnotations;
using System.Text;
using ECommerce.Api.Mail;
using ECommerce.Application.Messaging;
using ECommerce.Persistence.Contexts;
using ECommerce.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace ECommerce.Api.Identity;

public sealed record ForgotPasswordCommand([Required, EmailAddress, StringLength(254)] string Email) : ICommand<bool>;
public sealed record ResetPasswordCommand([Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(2048)] string Code,
    [Required, StringLength(100, MinimumLength = 10)] string Password) : ICommand<string[]>;

public sealed class PasswordResetHandlers(UserManager<AppUser> users, MailQueue mail,
    ECommerceDbContext commerce, IConfiguration config)
    : IRequestHandler<ForgotPasswordCommand, bool>, IRequestHandler<ResetPasswordCommand, string[]>
{
    internal static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(1);
    private const string InvalidCode = "Sıfırlama bağlantısı geçersiz veya süresi dolmuş.";

    public async Task<bool> Handle(ForgotPasswordCommand request, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user?.Email is null || !await users.HasPasswordAsync(user)) return true;
        var token = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(await users.GeneratePasswordResetTokenAsync(user)));
        var baseUrl = config["Authentication:FrontendUrl"]!.TrimEnd('/');
        var link = $"{baseUrl}/reset-password#email={Uri.EscapeDataString(user.Email)}&code={token}";
        mail.Add(user.Email, "ECommerce parola sıfırlama",
            $"Parolanızı bir saat içinde şu bağlantıdan yenileyin:\n{link}\n\nBu isteği siz yapmadıysanız mesajı yok sayabilirsiniz.",
            DateTime.UtcNow.Add(TokenLifetime));
        await commerce.SaveChangesAsync(ct);
        return true;
    }

    public async Task<string[]> Handle(ResetPasswordCommand request, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !await users.HasPasswordAsync(user)) return [InvalidCode];
        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Code)); }
        catch (FormatException) { return [InvalidCode]; }

        var result = await users.ResetPasswordAsync(user, token, request.Password);
        return result.Errors.Select(error => error.Code == "InvalidToken" ? InvalidCode : error.Description).ToArray();
    }
}
