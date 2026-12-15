using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;

namespace Sgpe.Api.Tests;

/// <summary>Levanta la API real contra un PostgreSQL efímero en Docker (aplica las migraciones reales).</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>Cuenta de la directora que siembra la API al arrancar (Admin__Email / Admin__Password).</summary>
    public const string AdminEmail = "directora@test.com";
    public const string AdminPasswordTemporal = "Temporal-Directora-1";

    private readonly PostgreSqlContainer _pg = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async Task InitializeAsync()
    {
        await _pg.StartAsync();

        // Program.cs lee la configuración al construir el host (antes de que la factory pueda inyectar
        // valores), por eso se usan variables de entorno.
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", _pg.GetConnectionString());
        Environment.SetEnvironmentVariable("Jwt__Key", "clave-de-pruebas-de-integracion-0123456789-abcdef");
        Environment.SetEnvironmentVariable("Expedientes__Key", "clave-expedientes-pruebas-integracion-0123456789");
        Environment.SetEnvironmentVariable("RateLimit__AuthPorMinuto", "1000"); // cada prueba registra su propio usuario
        Environment.SetEnvironmentVariable("Admin__Email", AdminEmail);
        Environment.SetEnvironmentVariable("Admin__Password", AdminPasswordTemporal);
        Environment.SetEnvironmentVariable("Seed__Demo", "false");
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
        builder.UseSetting("environment", Environments.Production);

    // xUnit v2 exige Task; WebApplicationFactory ya define DisposeAsync(): ValueTask, así que se implementa explícito.
    async Task IAsyncLifetime.DisposeAsync()
    {
        await _pg.DisposeAsync();
        await base.DisposeAsync();
    }
}
