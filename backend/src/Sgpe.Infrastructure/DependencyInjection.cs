using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sgpe.Application.Abstractions;
using Sgpe.Infrastructure.Persistence;
using Sgpe.Infrastructure.Security;

namespace Sgpe.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Se lee ConnectionStrings:Default (o la variable DATABASE_URL); se acepta la URL de Neon.
        var conn = config.GetConnectionString("Default") ?? config["DATABASE_URL"]
                   ?? throw new InvalidOperationException(
                       "Falta la cadena de conexión: define ConnectionStrings__Default o DATABASE_URL.");

        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(ConnectionStringHelper.Normalizar(conn)));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        var jwt = config.GetSection(JwtOptions.Seccion).Get<JwtOptions>() ?? new JwtOptions();
        if (jwt.Key.Length < 32)
            throw new InvalidOperationException("Jwt:Key debe tener al menos 32 caracteres (variable Jwt__Key).");
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.Seccion));

        var exp = config.GetSection(ExpedienteOptions.Seccion).Get<ExpedienteOptions>() ?? new ExpedienteOptions();
        if (exp.Key.Length < 32)
            throw new InvalidOperationException("Expedientes:Key debe tener al menos 32 caracteres (variable Expedientes__Key).");
        services.Configure<ExpedienteOptions>(config.GetSection(ExpedienteOptions.Seccion));

        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<ICifradorExpediente, AesGcmCifrador>();
        services.AddSingleton<IPasswordGenerator, PasswordGenerator>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        return services;
    }
}
