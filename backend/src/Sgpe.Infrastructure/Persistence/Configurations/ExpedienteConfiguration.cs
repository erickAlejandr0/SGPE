using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sgpe.Domain.Entities;

namespace Sgpe.Infrastructure.Persistence.Configurations;

// Un expediente nunca se borra en cascada: ni al borrar un paciente ni al borrar una cita.

public class ExpedienteConfiguration : IEntityTypeConfiguration<Expediente>
{
    public void Configure(EntityTypeBuilder<Expediente> e)
    {
        e.HasOne(x => x.Paciente).WithOne().HasForeignKey<Expediente>(x => x.PacienteId)
            .OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Psicologo).WithMany().HasForeignKey(x => x.PsicologoId)
            .OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => x.PacienteId).IsUnique();
        e.HasIndex(x => x.PsicologoId);
    }
}

public class EntradaClinicaConfiguration : IEntityTypeConfiguration<EntradaClinica>
{
    public void Configure(EntityTypeBuilder<EntradaClinica> e)
    {
        e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(30);
        e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
        e.Property(x => x.MotivoAnulacion).HasMaxLength(500);
        e.Property(x => x.Revision).IsConcurrencyToken();
        e.HasOne(x => x.Expediente).WithMany(x => x.Entradas).HasForeignKey(x => x.ExpedienteId)
            .OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Cita).WithMany().HasForeignKey(x => x.CitaId)
            .OnDelete(DeleteBehavior.SetNull);
        e.HasIndex(x => new { x.PsicologoId, x.ExpedienteId });
    }
}

public class EntradaVersionConfiguration : IEntityTypeConfiguration<EntradaVersion>
{
    public void Configure(EntityTypeBuilder<EntradaVersion> e)
    {
        e.Property(x => x.ContenidoCifrado).IsRequired();
        e.Property(x => x.Motivo).HasMaxLength(500);
        e.Property(x => x.Hash).HasMaxLength(64).IsRequired();
        e.Property(x => x.HashAnterior).HasMaxLength(64);
        e.HasOne(x => x.Entrada).WithMany(x => x.Versiones).HasForeignKey(x => x.EntradaId)
            .OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.EntradaId, x.Numero }).IsUnique();
    }
}

public class AccesoExpedienteConfiguration : IEntityTypeConfiguration<AccesoExpediente>
{
    public void Configure(EntityTypeBuilder<AccesoExpediente> e)
    {
        e.Property(x => x.Accion).HasMaxLength(40).IsRequired();
        e.HasIndex(x => new { x.PsicologoId, x.Fecha });
    }
}
