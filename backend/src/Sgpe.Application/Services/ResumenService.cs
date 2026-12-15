using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Abstractions;
using Sgpe.Application.Dtos;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Services;

public interface IResumenService
{
    /// <param name="desde">Inicio del día del cliente (UTC).</param>
    /// <param name="hasta">Fin del día del cliente (UTC).</param>
    Task<ResumenDto> ObtenerAsync(int psicologoId, DateTime? desde, DateTime? hasta, CancellationToken ct = default);
}

public class ResumenService(IAppDbContext db, TimeProvider reloj) : IResumenService
{
    public async Task<ResumenDto> ObtenerAsync(int psicologoId, DateTime? desde, DateTime? hasta, CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var d = CitaService.Utc(desde ?? ahora.Date);
        var h = CitaService.Utc(hasta ?? ahora.Date.AddDays(1));

        var citas = db.Citas.AsNoTracking().Where(c => c.PsicologoId == psicologoId);

        var activos = await db.Pacientes.CountAsync(p => p.PsicologoId == psicologoId && p.Activo, ct);
        var hoy = await citas.CountAsync(c => c.Inicio >= d && c.Inicio < h && c.Estado != EstadoCita.Cancelada, ct);
        var pendientes = await citas.CountAsync(c => c.Inicio >= ahora && c.Estado == EstadoCita.Programada, ct);
        var proximas = await citas.Include(c => c.Paciente)
            .Where(c => c.Inicio >= ahora && c.Estado == EstadoCita.Programada)
            .OrderBy(c => c.Inicio).Take(5).ToListAsync(ct);

        return new ResumenDto(activos, hoy, pendientes, proximas.Select(CitaService.ToDto).ToList());
    }
}
