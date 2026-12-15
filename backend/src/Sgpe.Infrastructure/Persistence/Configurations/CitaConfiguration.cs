using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sgpe.Domain.Entities;

namespace Sgpe.Infrastructure.Persistence.Configurations;

public class CitaConfiguration : IEntityTypeConfiguration<Cita>
{
    public void Configure(EntityTypeBuilder<Cita> e)
    {
        e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
        e.Property(x => x.Notas).HasMaxLength(2000);
        e.HasOne(x => x.Paciente).WithMany(p => p.Citas)
            .HasForeignKey(x => x.PacienteId).OnDelete(DeleteBehavior.Cascade);
        e.HasOne(x => x.Psicologo).WithMany(p => p.Citas)
            .HasForeignKey(x => x.PsicologoId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.PsicologoId, x.Inicio });
    }
}
