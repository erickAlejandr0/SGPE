using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sgpe.Domain.Entities;

namespace Sgpe.Infrastructure.Persistence.Configurations;

// Los casos y su historial no se borran en cascada: la trazabilidad debe sobrevivir.

public class CasoElevadoConfiguration : IEntityTypeConfiguration<CasoElevado>
{
    public void Configure(EntityTypeBuilder<CasoElevado> e)
    {
        e.Property(x => x.Motivo).HasConversion<string>().HasMaxLength(30);
        e.Property(x => x.Urgencia).HasConversion<string>().HasMaxLength(20);
        e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
        e.Property(x => x.Resultado).HasConversion<string>().HasMaxLength(30);
        e.Property(x => x.Asunto).HasMaxLength(200).IsRequired();
        e.Property(x => x.Revision).IsConcurrencyToken();
        e.HasOne(x => x.Paciente).WithMany().HasForeignKey(x => x.PacienteId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Psicologo).WithMany().HasForeignKey(x => x.PsicologoId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.Estado, x.Urgencia });
        e.HasIndex(x => x.PsicologoId);
    }
}

public class CasoEventoConfiguration : IEntityTypeConfiguration<CasoEvento>
{
    public void Configure(EntityTypeBuilder<CasoEvento> e)
    {
        e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(30);
        e.Property(x => x.Texto).HasMaxLength(500);
        e.HasOne(x => x.Caso).WithMany(c => c.Eventos).HasForeignKey(x => x.CasoId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.CasoId, x.Fecha });
    }
}
