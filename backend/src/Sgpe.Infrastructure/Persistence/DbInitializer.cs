using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sgpe.Application.Abstractions;
using Sgpe.Domain.Entities;

namespace Sgpe.Infrastructure.Persistence;

public static class DbInitializer
{
    public const string DemoEmail = "demo@sgpe.com";
    public const string DemoPassword = "Demo1234!";

    /// <summary>Aplica las migraciones pendientes y, opcionalmente, crea datos demo.</summary>
    public static async Task InicializarBaseDeDatosAsync(this IServiceProvider services, bool sembrarDemo)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        if (sembrarDemo)
            await SembrarDemoAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>());
    }

    public static async Task SembrarDemoAsync(AppDbContext db, IPasswordHasher hasher)
    {
        if (await db.Psicologos.AnyAsync(p => p.Email == DemoEmail)) return;

        var psi = new Psicologo { Nombre = "Dra. Demo", Email = DemoEmail, PasswordHash = hasher.Hash(DemoPassword) };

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
