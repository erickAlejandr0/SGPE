using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Abstractions;
using Sgpe.Domain.Entities;

namespace Sgpe.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<Psicologo> Psicologos => Set<Psicologo>();
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Cita> Citas => Set<Cita>();
    public DbSet<Expediente> Expedientes => Set<Expediente>();
    public DbSet<EntradaClinica> Entradas => Set<EntradaClinica>();
    public DbSet<EntradaVersion> Versiones => Set<EntradaVersion>();
    public DbSet<AccesoExpediente> Accesos => Set<AccesoExpediente>();

    protected override void OnModelCreating(ModelBuilder b) =>
        b.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
