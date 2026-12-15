using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sgpe.Domain.Entities;

namespace Sgpe.Infrastructure.Persistence.Configurations;

public class PsicologoConfiguration : IEntityTypeConfiguration<Psicologo>
{
    public void Configure(EntityTypeBuilder<Psicologo> e)
    {
        e.HasIndex(x => x.Email).IsUnique();
        e.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
        e.Property(x => x.Email).HasMaxLength(200).IsRequired();
        e.Property(x => x.PasswordHash).HasMaxLength(100).IsRequired();
    }
}
