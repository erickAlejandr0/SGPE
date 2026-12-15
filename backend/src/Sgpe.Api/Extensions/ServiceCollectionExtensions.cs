using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Sgpe.Api.Middleware;
using Sgpe.Application.Abstractions;
using Sgpe.Domain.Entities;
using Sgpe.Infrastructure.Security;

namespace Sgpe.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration config)
    {
        var jwt = config.GetSection(JwtOptions.Seccion).Get<JwtOptions>() ?? new JwtOptions();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Issuer,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
                o.Events = new JwtBearerEvents { OnTokenValidated = ValidarCuentaAsync };
            });
        services.AddAuthorization();
        return services;
    }

    /// <summary>
    /// Un token válido no basta: en cada petición se consulta la cuenta. Si fue desactivada se rechaza (401) y los
    /// roles se toman de la base de datos, no del token, de modo que quitar un rol o un acceso surte efecto al instante.
    /// </summary>
    private static async Task ValidarCuentaAsync(TokenValidatedContext ctx)
    {
        if (!int.TryParse(ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
        {
            ctx.Fail("Token sin cuenta.");
            return;
        }

        var db = ctx.HttpContext.RequestServices.GetRequiredService<IAppDbContext>();
        var cuenta = await db.Psicologos.AsNoTracking().Where(p => p.Id == id)
            .Select(p => new { p.Activo, p.Roles, p.DebeCambiarPassword })
            .FirstOrDefaultAsync(ctx.HttpContext.RequestAborted);
        if (cuenta is not { Activo: true })
        {
            ctx.Fail("Cuenta no disponible.");
            return;
        }

        var identity = (ClaimsIdentity)ctx.Principal!.Identity!;
        foreach (var c in identity.FindAll(c => c.Type == identity.RoleClaimType || c.Type == ClaimTypes.Role || c.Type == "cpw").ToList())
            identity.RemoveClaim(c);
        foreach (var rol in cuenta.Roles.Nombres())
            identity.AddClaim(new Claim(identity.RoleClaimType, rol));
        if (cuenta.DebeCambiarPassword)
            identity.AddClaim(new Claim("cpw", "1"));
    }

    /// <summary>Limita intentos de login/registro por IP (fuerza bruta).</summary>
    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services, IConfiguration config) =>
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
                ctx.Connection.RemoteIpAddress?.ToString() ?? "anon",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = config.GetValue("RateLimit:AuthPorMinuto", 10), Window = TimeSpan.FromMinutes(1) }));
        });

    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddControllers()
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddHttpContextAccessor();
        services.AddScoped<IContextoSolicitud, ContextoSolicitud>();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();
        services.AddOpenApi();
        return services;
    }
}
