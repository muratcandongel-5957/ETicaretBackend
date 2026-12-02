using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ECommerce.Application.Messaging;
using ECommerce.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
namespace ECommerce.Api.Identity;

public sealed class AuthService(UserManager<AppUser> users, IConfiguration configuration)
{
    public async Task<AuthResult> IssueAsync(AppUser user)
    {
        var roles = (await users.GetRolesAsync(user)).ToArray();
        var expiry = DateTime.UtcNow.AddMinutes(30);
        var claims = new List<Claim> {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName), new(ClaimTypes.Email, user.Email!)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var token = new JwtSecurityToken(configuration["Jwt:Issuer"], configuration["Jwt:Audience"],
            claims, expires: expiry, signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:SigningKey"]!)),
                SecurityAlgorithms.HmacSha256));
        return new(true, new JwtSecurityTokenHandler().WriteToken(token), expiry,
            new(user.Id, user.Email!, user.FullName, roles), []);
    }
    public static AuthResult Failure(params string[] errors) => new(false, null, null, null, errors);
}
public sealed class RegisterHandler(UserManager<AppUser> users, AuthService auth)
    : IRequestHandler<RegisterCommand, AuthResult>
{
    public async Task<AuthResult> Handle(RegisterCommand r, CancellationToken ct)
    {
        var email = r.Email.Trim();
        var user = new AppUser { Id = Guid.NewGuid(), UserName = email, Email = email, FullName = r.FullName.Trim() };
        var result = await users.CreateAsync(user, r.Password);
        if (!result.Succeeded) return AuthService.Failure(result.Errors.Select(e => e.Description).ToArray());
        return await auth.IssueAsync(user);
    }
}
public sealed class LoginHandler(UserManager<AppUser> users, SignInManager<AppUser> signIn, AuthService auth)
    : IRequestHandler<LoginCommand, AuthResult>
{
    public async Task<AuthResult> Handle(LoginCommand r, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(r.Email.Trim());
        if (user is null) return AuthService.Failure("E-posta veya parola hatalı.");
        var result = await signIn.CheckPasswordSignInAsync(user, r.Password, lockoutOnFailure: true);
        if (!result.Succeeded) return AuthService.Failure("E-posta veya parola hatalı ya da hesap geçici olarak kilitli.");
        return await auth.IssueAsync(user);
    }
}
