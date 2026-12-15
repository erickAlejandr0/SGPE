using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Sgpe.Infrastructure.Persistence;

/// <summary>Solo lo usan las herramientas `dotnet ef` para crear migraciones sin arrancar la app.</summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=sgpe;Username=postgres;Password=postgres")
            .Options;
        return new AppDbContext(options);
    }
}
