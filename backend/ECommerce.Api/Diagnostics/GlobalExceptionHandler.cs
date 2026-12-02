using System.Diagnostics;
using ECommerce.Application.Abstractions.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Diagnostics;

internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
        var status = exception switch
        {
            BasketException { Error: BasketError.NotFound } => StatusCodes.Status404NotFound,
            BasketException => StatusCodes.Status409Conflict,
            BadHttpRequestException badRequest => badRequest.StatusCode,
            _ => StatusCodes.Status500InternalServerError
        };

        if (status >= 500)
            logger.LogError(exception, "HTTP {RequestMethod} isteği işlenemedi. {TraceId}", context.Request.Method, traceId);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = exception is BasketException ? exception.Message
                : status >= 500 ? "Beklenmeyen bir sunucu hatası oluştu." : "İstek işlenemedi.",
            Extensions = { ["traceId"] = traceId }
        };
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, options: null,
            contentType: "application/problem+json", cancellationToken: cancellationToken);
        return true;
    }
}
