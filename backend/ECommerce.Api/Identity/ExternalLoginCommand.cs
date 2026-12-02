using ECommerce.Application.Messaging;
using ECommerce.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
namespace ECommerce.Api.Identity;

public sealed record ExternalLoginCommand(string Provider, string ProviderKey, string? Email,
    string? FullName) : ICommand<AuthResult>;
public sealed class ExternalLoginHandler(UserManager<AppUser> users, AuthService auth)
    : IRequestHandler<ExternalLoginCommand, AuthResult>
{
    public async Task<AuthResult> Handle(ExternalLoginCommand request, CancellationToken ct)
    {
        var user = await users.FindByLoginAsync(request.Provider, request.ProviderKey);
        if (user is null)
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                await users.FindByEmailAsync(request.Email) is not null)
                return AuthService.Failure("Harici hesap bağlanamadı.");
            user = new AppUser { Id = Guid.NewGuid(), UserName = request.Email,
                Email = request.Email, FullName = request.FullName ?? request.Email };
            var created = await users.CreateAsync(user);
            if (!created.Succeeded) return AuthService.Failure("Harici hesap oluşturulamadı.");
            var linked = await users.AddLoginAsync(user, new UserLoginInfo(request.Provider,
                request.ProviderKey, request.Provider));
            if (!linked.Succeeded)
            {
                await users.DeleteAsync(user);
                return AuthService.Failure("Harici hesap bağlanamadı.");
            }
        }
        if (await users.IsLockedOutAsync(user)) return AuthService.Failure("Hesap kilitli.");
        return await auth.IssueAsync(user);
    }
}
