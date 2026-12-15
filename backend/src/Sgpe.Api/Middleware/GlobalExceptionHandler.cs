using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Sgpe.Application.Common;

namespace Sgpe.Api.Middleware;

/// <summary>Traduce las excepciones de negocio a respuestas ProblemDetails con el código HTTP adecuado.</summary>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        var (status, titulo) = ex switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, ex.Message),
            ConflictException => (StatusCodes.Status409Conflict, ex.Message),
            BusinessRuleException => (StatusCodes.Status400BadRequest, ex.Message),
            UnauthorizedAppException => (StatusCodes.Status401Unauthorized, ex.Message),
            _ => (StatusCodes.Status500InternalServerError, "Ocurrió un error inesperado.")
        };

        if (status >= 500) logger.LogError(ex, "Error no controlado");

        ctx.Response.StatusCode = status;
        await ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Title = titulo }, ct);
        return true;
    }
}
