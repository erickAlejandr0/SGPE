using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sgpe.Application.Abstractions;
using Sgpe.Domain.Entities;

namespace Sgpe.Infrastructure.Persistence;

/// <summary>Cuenta de la directora que se crea al arrancar (Admin__Email / Admin__Password).</summary>
public record AdminInicial(string Email, string Password, string Nombre);

public enum ResultadoSiembraAdmin { Creado, YaExistia }

public static class DbInitializer
{
    public const string DemoEmail = "demo@sgpe.com";
    public const string DemoPassword = "Demo1234!";

    /// <summary>Aplica las migraciones pendientes y, opcionalmente, crea la cuenta de la directora y datos demo.</summary>
    public static async Task InicializarBaseDeDatosAsync(this IServiceProvider services, bool sembrarDemo, AdminInicial? admin = null)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        await db.Database.MigrateAsync();

        if (admin is not null)
        {
            var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbInitializer));
            var r = await SembrarAdminAsync(db, hasher, admin);
            if (r == ResultadoSiembraAdmin.Creado) log.LogInformation("Cuenta de la directora creada; deberá cambiar la contraseña en su primer ingreso.");
            else log.LogWarning("Admin:Email ya existe: no se modifica ninguna cuenta existente. Para dar el rol de administrador usa el panel de personal.");
        }

        if (sembrarDemo) await SembrarDemoAsync(db, hasher);
    }

    /// <summary>
    /// Crea la cuenta de la directora (psicóloga y administradora) solo si el correo no existe.
    /// Nunca asciende una cuenta existente: así nadie obtiene el rol registrándose antes con ese correo.
    /// </summary>
    public static async Task<ResultadoSiembraAdmin> SembrarAdminAsync(AppDbContext db, IPasswordHasher hasher, AdminInicial admin)
    {
        var email = admin.Email.Trim().ToLowerInvariant();
        if (await db.Psicologos.AnyAsync(p => p.Email == email)) return ResultadoSiembraAdmin.YaExistia;

        db.Psicologos.Add(new Psicologo
        {
            Nombre = admin.Nombre, Email = email, PasswordHash = hasher.Hash(admin.Password),
            Roles = Rol.Psicologo | Rol.Admin, DebeCambiarPassword = true
        });
        await db.SaveChangesAsync();
        return ResultadoSiembraAdmin.Creado;
    }

    public static async Task SembrarDemoAsync(AppDbContext db, IPasswordHasher hasher)
    {
        if (await db.Psicologos.AnyAsync(p => p.Email == DemoEmail)) return;

        var psi = new Psicologo { Nombre = "Dra. Demo", Email = DemoEmail, PasswordHash = hasher.Hash(DemoPassword), Roles = Rol.Psicologo | Rol.Admin };

        var pacientes = new[]
        {
            new Paciente { Nombre = "Ana", Apellido = "Martínez", Email = "ana@example.com", Telefono = "5551110001", FechaNacimiento = new DateOnly(1994, 3, 12), Motivo = "Ansiedad laboral" },
            new Paciente { Nombre = "Luis", Apellido = "Hernández", Email = "luis@example.com", Telefono = "5551110002", FechaNacimiento = new DateOnly(1988, 7, 2), Motivo = "Duelo" },
            new Paciente { Nombre = "Sofía", Apellido = "Ramírez", Telefono = "5551110003", FechaNacimiento = new DateOnly(2001, 11, 25), Motivo = "Estrés académico" },
        };
        foreach (var p in pacientes) psi.Pacientes.Add(p);

        var hoy = DateTime.UtcNow.Date;
        psi.Citas.Add(new Cita { Paciente = pacientes[0], Inicio = hoy.AddHours(15) });
        psi.Citas.Add(new Cita { Paciente = pacientes[1], Inicio = hoy.AddDays(1).AddHours(16) });
        psi.Citas.Add(new Cita { Paciente = pacientes[2], Inicio = hoy.AddDays(-3).AddHours(14), Estado = EstadoCita.Completada, Notas = "Primera sesión. Buena disposición." });

        db.Psicologos.Add(psi);
        await db.SaveChangesAsync();
    }
}
