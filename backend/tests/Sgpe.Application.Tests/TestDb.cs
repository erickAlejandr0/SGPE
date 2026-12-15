using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Abstractions;
using Sgpe.Application.Services;
using Sgpe.Domain.Entities;
using Sgpe.Infrastructure.Persistence;
using Sgpe.Infrastructure.Security;

namespace Sgpe.Application.Tests;

/// <summary>Base de datos SQLite en memoria con el modelo real de EF Core (una por prueba).</summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");
    public AppDbContext Db { get; }
    public ContextoPrueba Contexto { get; } = new();
    public IAuditoria Auditoria { get; }

    public TestDb()
    {
        _conn.Open();
        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conn).Options);
        Db.Database.EnsureCreated();
        Auditoria = new AuditoriaService(Db, Contexto, TimeProvider.System);
    }

    public Psicologo NuevoPsicologo(string email = "psi@test.com", Rol roles = Rol.Psicologo, bool activo = true)
    {
        var p = new Psicologo { Nombre = "Psi", Email = email, PasswordHash = new BCryptPasswordHasher().Hash("Clave1234"), Roles = roles, Activo = activo };
        Db.Psicologos.Add(p);
        Db.SaveChanges();
        return p;
    }

    public Paciente NuevoPaciente(Psicologo psi, string nombre = "Ana", string apellido = "Lopez", bool activo = true)
    {
        var p = new Paciente { PsicologoId = psi.Id, Nombre = nombre, Apellido = apellido, Activo = activo };
        Db.Pacientes.Add(p);
        Db.SaveChanges();
        return p;
    }

    public void Dispose()
    {
        Db.Dispose();
        _conn.Dispose();
    }
}

public sealed class RelojFijo(DateTime utc) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(utc, DateTimeKind.Utc));
}

public sealed class ContextoPrueba : IContextoSolicitud
{
    public string? Ip { get; set; } = "127.0.0.1";
    public string Contexto { get; set; } = "psicologo";
}
