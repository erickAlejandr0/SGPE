using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sgpe.Domain.Entities;

namespace Sgpe.Infrastructure.Persistence.Configurations;

public class PacienteConfiguration : IEntityTypeConfiguration<Paciente>
{
    public void Configure(EntityTypeBuilder<Paciente> e)
    {
        e.Property(x => x.Nombre).HasMaxLength(100).IsRequired();
        e.Property(x => x.Apellido).HasMaxLength(100).IsRequired();
        e.Property(x => x.Email).HasMaxLength(200);
        e.Property(x => x.Telefono).HasMaxLength(30);
        e.Property(x => x.Motivo).HasMaxLength(1000);
        e.HasOne(x => x.Psicologo).WithMany(p => p.Pacientes)
            .HasForeignKey(x => x.PsicologoId).OnDelete(DeleteBehavior.Cascade);
        e.HasIndex(x => x.PsicologoId);
    }
}
