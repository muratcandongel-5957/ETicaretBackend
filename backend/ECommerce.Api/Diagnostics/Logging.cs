using System.Diagnostics;
using System.Security.Claims;
using Serilog;
using Serilog.Events;

namespace ECommerce.Api.Diagnostics;

internal static class Logging
{
    public static void AddApplicationLogging(this WebApplicationBuilder builder)
    {
        builder.Services.AddSerilog((services, logger) =>
        {
            var config = services.GetRequiredService<IConfiguration>();
            logger.ReadFrom.Configuration(config)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", "ECommerce.Api")
                .WriteTo.Console(outputTemplate:
                    "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}");

            var seqUrl = config["Seq:ServerUrl"];
            if (!string.IsNullOrWhiteSpace(seqUrl))
                logger.WriteTo.Seq(seqUrl, apiKey: config["Seq:ApiKey"]);
        });
    }

    public static void UseApplicationRequestLogging(this WebApplication app)
    {
        app.UseSerilogRequestLogging(options =>
        {
            options.GetLevel = (context, _, error) => error is not null || context.Response.StatusCode >= 500
                ? LogEventLevel.Error
                : LogEventLevel.Information;
            options.EnrichDiagnosticContext = (diagnostics, context) =>
            {
                diagnostics.Set("TraceId", Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier);
                if (context.User.FindFirstValue(ClaimTypes.NameIdentifier) is { } userId)
                    diagnostics.Set("UserId", userId);
            };
        });
    }
}
