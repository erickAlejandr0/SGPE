using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sgpe.Domain.Entities;

namespace Sgpe.Infrastructure.Persistence.Configurations;

public class EventoAuditoriaConfiguration : IEntityTypeConfiguration<EventoAuditoria>
{
    public void Configure(EntityTypeBuilder<EventoAuditoria> e)
    {
        e.Property(x => x.Contexto).HasMaxLength(20).IsRequired();
        e.Property(x => x.Accion).HasMaxLength(60).IsRequired();
        e.Property(x => x.EntidadTipo).HasMaxLength(30);
        e.Property(x => x.Detalle).HasMaxLength(500);
        e.Property(x => x.Ip).HasMaxLength(45);
        // Sin claves foráneas a propósito: el registro de auditoría no debe depender de las cuentas ni bloquear cambios en ellas.
        e.HasIndex(x => x.Fecha);
        e.HasIndex(x => new { x.ActorId, x.Fecha });
    }
}
