using Microsoft.AspNetCore.Mvc;

namespace Sgpe.Api.Middleware;

/// <summary>
/// Una cuenta con contraseña temporal solo puede cambiarla (o consultar su perfil). Lo impone el servidor:
/// no depende de que el frontend respete la pantalla de cambio.
/// </summary>
public class CambioPasswordPendienteMiddleware(RequestDelegate next)
{
    private static readonly string[] Permitidas = ["/api/auth/cambiar-password", "/api/auth/me"];

    public async Task InvokeAsync(HttpContext ctx)
    {
        var pendiente = ctx.User.Identity?.IsAuthenticated == true && ctx.User.HasClaim("cpw", "1");
        if (pendiente && ctx.Request.Path.StartsWithSegments("/api")
            && !Permitidas.Any(p => ctx.Request.Path.Equals(p, StringComparison.OrdinalIgnoreCase)))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            await ctx.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Debes cambiar tu contraseña temporal antes de continuar."
            });
            return;
        }
        await next(ctx);
    }
}
