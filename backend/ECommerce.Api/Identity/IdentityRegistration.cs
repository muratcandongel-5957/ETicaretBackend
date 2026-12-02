using System.Text;
using System.Security.Claims;
using ECommerce.Persistence.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
namespace ECommerce.Api.Identity;

public static class IdentityRegistration
{
    public static void AddAppIdentity(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<JwtOptions>().Bind(config.GetSection("Jwt")).ValidateDataAnnotations().ValidateOnStart();
        services.Configure<DataProtectionTokenProviderOptions>(options =>
            options.TokenLifespan = PasswordResetHandlers.TokenLifetime);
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
            o.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    // Tarayıcı WebSocket/SSE bağlantısı Authorization başlığını taşıyamaz.
                    var path = context.HttpContext.Request.Path;
                    if ((path == "/hubs/basket" || path == "/hubs/orders") &&
                        context.Request.Query["access_token"] is { Count: 1 } token)
                        context.Token = token[0];
                    return Task.CompletedTask;
                },
                OnTokenValidated = async context =>
                {
                    var principal = context.Principal!;
                    if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                    {
                        context.Fail("Oturum geçersiz.");
                        return;
                    }
                    var db = context.HttpContext.RequestServices.GetRequiredService<IdentityContext>();
                    var stamp = await db.Users.Where(user => user.Id == userId)
                        .Select(user => user.SecurityStamp).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
                    if (stamp is null || principal.FindFirstValue("session_stamp") != RefreshTokenService.Hash(stamp))
                        context.Fail("Oturum sona erdi.");
                }
            };
            o.TokenValidationParameters = new() {
                ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true,
                ValidateIssuerSigningKey = true, ValidIssuer = config["Jwt:Issuer"],
                ValidAudience = config["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                ClockSkew = TimeSpan.FromSeconds(config.GetValue<int>("Jwt:ClockSkewSeconds", 10))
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
        services.AddAuthorization(options =>
        {
            foreach (var permission in Permissions.Endpoints.Select(item => item.Key).Append(Permissions.Admin))
                options.AddPolicy(permission, policy => policy.RequireAuthenticatedUser()
                    .AddRequirements(new PermissionRequirement(permission)));
        });
        services.AddScoped<PermissionAccess>();
        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        services.AddScoped<AuthService>();
        services.AddScoped<RefreshTokenService>();
    }
}
