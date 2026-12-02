using ECommerce.Api.Contracts;
using ECommerce.Api.Diagnostics;
using ECommerce.Api.Identity;
using ECommerce.Api.Mail;
using ECommerce.Api.Realtime;
using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Messaging;
using ECommerce.Api.Services;
using ECommerce.Api.Validators;
using ECommerce.Infrastructure;
using ECommerce.Persistence;
using ECommerce.Persistence.Contexts;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Npgsql;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddJsonFile("appsettings.Development.local.json", optional: true, reloadOnChange: true);
}

builder.AddApplicationLogging();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<IProductChangePublisher, SignalRProductChangePublisher>();
builder.Services.AddSingleton<IShoppingChangePublisher, SignalRShoppingChangePublisher>();
var protection = builder.Services.AddDataProtection().SetApplicationName("ECommerce.Api");
if (!string.IsNullOrWhiteSpace(builder.Configuration["DataProtection:KeysPath"]))
    protection.PersistKeysToFileSystem(new DirectoryInfo(builder.Configuration["DataProtection:KeysPath"]!));
builder.Services.AddScoped<MailQueue>();
builder.Services.AddHostedService<MailDelivery>();

var allowedOrigins = (builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Select(origin => origin.Trim().TrimEnd('/'))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (allowedOrigins.Length > 0)
{
    builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins)
            .WithMethods("GET", "POST", "PUT", "DELETE")
            .AllowAnyHeader()));
}

builder.Services.AddControllers();
builder.Services.AddRateLimiter(options => {
    options.RejectionStatusCode = 429;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 15, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddAppIdentity(builder.Configuration);
builder.Services.AddScoped<IMediator, Mediator>();
foreach (var assembly in new[] { typeof(IMediator).Assembly, typeof(AuthService).Assembly })
foreach (var type in assembly.GetTypes().Where(t => !t.IsAbstract && !t.IsInterface))
foreach (var contract in type.GetInterfaces().Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)))
    builder.Services.AddScoped(contract, type);
builder.Services.AddOpenApi();
builder.Services.AddScoped<IValidator<ProductRequest>, ProductRequestValidator>();
builder.Services.AddScoped<IValidator<CustomerRequest>, CustomerRequestValidator>();
builder.Services.AddScoped<IValidator<OrderRequest>, OrderRequestValidator>();
// Her dış katman yalnızca kendi somut bağımlılıklarını kaydeder.
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddPersistenceServices(builder.Configuration);
builder.Services.AddHostedService<ProductSearchReindexService>();

var app = builder.Build();
await app.InitializeIdentityAsync();
await using (var scope = app.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<ECommerceDbContext>().Database.MigrateAsync();

app.UseApplicationRequestLogging();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseRouting();

if (allowedOrigins.Length > 0)
{
    app.UseCors("Frontend");
}

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/api/health/database", async (IConfiguration configuration, CancellationToken cancellationToken) =>
{
    var connectionString = configuration.GetConnectionString("Postgres");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return Results.Problem("PostgreSQL bağlantısı yapılandırılmamış.", statusCode: 503);
    }

    try
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT 1", connection);
        await command.ExecuteScalarAsync(cancellationToken);
        return Results.Ok(new { status = "ok", database = "postgresql" });
    }
    catch (NpgsqlException)
    {
        return Results.Problem("PostgreSQL bağlantısı kurulamadı.", statusCode: 503);
    }
});

app.MapControllers();
app.MapHub<ProductHub>("/hubs/products");
app.MapHub<BasketHub>("/hubs/basket", options => options.CloseOnAuthenticationExpiration = true);
app.MapHub<OrderHub>("/hubs/orders", options => options.CloseOnAuthenticationExpiration = true);

app.Run();
