using System.Text;
using ECommerce.Persistence.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
namespace ECommerce.Api.Identity;

public static class IdentityRegistration
{
    public static void AddAppIdentity(this IServiceCollection services, IConfiguration config)
    {
        var key = config["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(key) || Encoding.UTF8.GetByteCount(key) < 32)
            throw new InvalidOperationException("Jwt:SigningKey en az 32 bayt olmalıdır. Ortam değişkeni veya user-secrets kullanın.");
        services.AddDbContext<IdentityContext>(o => o.UseNpgsql(config.GetConnectionString("Postgres")));
        services.AddIdentityCore<AppUser>(o => {
            o.User.RequireUniqueEmail = true;
            o.Password.RequiredLength = 10;
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        }).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<IdentityContext>().AddSignInManager().AddDefaultTokenProviders();
        var auth = services.AddAuthentication(o => {
            o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            o.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        }).AddJwtBearer(o => {
            o.TokenValidationParameters = new() {
                ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true,
                ValidateIssuerSigningKey = true, ValidIssuer = config["Jwt:Issuer"],
                ValidAudience = config["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                ClockSkew = TimeSpan.FromSeconds(30)
            };
        }).AddCookie(IdentityConstants.ExternalScheme, o => {
            o.Cookie.Name = "ecommerce.external";
            o.ExpireTimeSpan = TimeSpan.FromMinutes(5);
        });
        foreach (var provider in new[] { "Google", "Facebook" })
        {
            if (!config.GetValue<bool>($"Authentication:{provider}:Enabled")) continue;
            var id = config[$"Authentication:{provider}:ClientId"];
            var secret = config[$"Authentication:{provider}:ClientSecret"];
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(secret))
                throw new InvalidOperationException($"{provider} ClientId/ClientSecret eksik.");
            if (provider == "Google") auth.AddGoogle(o => {
                o.ClientId = id; o.ClientSecret = secret; o.SignInScheme = IdentityConstants.ExternalScheme;
                o.Events.OnRemoteFailure = context => {
                    context.HandleResponse();
                    context.Response.Redirect(config["Authentication:FrontendUrl"]!.TrimEnd('/') + "/login?externalError=true");
                    return Task.CompletedTask;
                };
            });
            else auth.AddFacebook(o => {
                o.AppId = id; o.AppSecret = secret; o.SignInScheme = IdentityConstants.ExternalScheme;
                o.Events.OnRemoteFailure = context => {
                    context.HandleResponse();
                    context.Response.Redirect(config["Authentication:FrontendUrl"]!.TrimEnd('/') + "/login?externalError=true");
                    return Task.CompletedTask;
                };
            });
        }
        services.AddAuthorization();
        services.AddScoped<AuthService>();
    }
}
