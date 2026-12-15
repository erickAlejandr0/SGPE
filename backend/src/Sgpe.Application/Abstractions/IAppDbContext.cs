using Microsoft.EntityFrameworkCore;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Abstractions;

/// <summary>Puerto de persistencia: la capa de aplicación depende de esto, no de EF concreto.</summary>
public interface IAppDbContext
{
    DbSet<Psicologo> Psicologos { get; }
    DbSet<Paciente> Pacientes { get; }
    DbSet<Cita> Citas { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
