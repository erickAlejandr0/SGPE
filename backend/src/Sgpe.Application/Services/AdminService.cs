using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Abstractions;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Services;

public interface IAdminService
{
    Task<ResumenAdminDto> ResumenAsync(CancellationToken ct = default);
    Task<List<PacienteAdminDto>> PacientesAsync(int adminId, string? q, int? psicologoId, CancellationToken ct = default);
    Task<PaginaAuditoriaDto> AuditoriaAsync(int adminId, DateTime? desde, DateTime? hasta, int? actorId, string? accion,
        long? antesDeId, int? limite, CancellationToken ct = default);
}

/// <summary>
/// Vistas globales de solo lectura para la dirección. Nunca incluyen contenido clínico: el acceso de la
/// dirección a expedientes ajenos queda fuera del sistema.
/// </summary>
public class AdminService(IAppDbContext db, IAuditoria auditoria, TimeProvider reloj) : IAdminService
{
    public const int DiasSinMovimiento = 7;
    public const int LimiteMaximo = 200;
    public const int LimitePorDefecto = 50;

    public async Task<ResumenAdminDto> ResumenAsync(CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var cuentas = await db.Psicologos.AsNoTracking().Where(p => p.Activo).Select(p => p.Roles).ToListAsync(ct);

        var abiertos = await db.Casos.AsNoTracking().Where(c => c.Estado != EstadoCaso.Cerrado)
            .Select(c => new { c.Urgencia, Ultimo = c.Eventos.Max(e => (DateTime?)e.Fecha) ?? c.CreadoEn })
            .ToListAsync(ct);
        var limite = ahora.AddDays(-DiasSinMovimiento);

        var porUrgencia = Enum.GetValues<UrgenciaCaso>().ToDictionary(u => u.ToString(), u => abiertos.Count(c => c.Urgencia == u));

        return new ResumenAdminDto(
            PersonalActivo: cuentas.Count,
            PsicologosActivos: cuentas.Count(r => r.HasFlag(Rol.Psicologo)),
            TotalPacientes: await db.Pacientes.CountAsync(ct),
            CasosAbiertos: abiertos.Count,
            CasosAbiertosPorUrgencia: porUrgencia,
            CasosSinMovimiento: abiertos.Count(c => c.Ultimo < limite),
            DiasSinMovimiento: DiasSinMovimiento,
            EventosUltimas24h: await db.EventosAuditoria.CountAsync(e => e.Fecha >= ahora.AddHours(-24), ct));
    }

    public async Task<List<PacienteAdminDto>> PacientesAsync(int adminId, string? q, int? psicologoId, CancellationToken ct = default)
    {
        var query = db.Pacientes.AsNoTracking().AsQueryable();
        if (psicologoId is { } p) query = query.Where(x => x.PsicologoId == p);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim().ToLower();
            query = query.Where(x => (x.Nombre + " " + x.Apellido).ToLower().Contains(t));
        }

        var filas = await query.OrderBy(x => x.Apellido).ThenBy(x => x.Nombre).Take(500)
            .Select(x => new PacienteAdminDto(
                x.Id, x.Nombre, x.Apellido, x.Activo, x.PsicologoId, x.Psicologo!.Nombre, x.CreadoEn,
                db.Casos.Count(c => c.PacienteId == x.Id && c.Estado != EstadoCaso.Cerrado)))
            .ToListAsync(ct);

        // Lo que se busca no se guarda (podría ser el nombre de un paciente): solo que se consultó.
        auditoria.Registrar(adminId, "listar_pacientes_admin", detalle: psicologoId is null ? null : $"psicólogo {psicologoId}");
        await db.SaveChangesAsync(ct);
        return filas.Select(f => f with { CreadoEn = CitaService.Utc(f.CreadoEn) }).ToList();
    }

    public async Task<PaginaAuditoriaDto> AuditoriaAsync(int adminId, DateTime? desde, DateTime? hasta, int? actorId, string? accion,
        long? antesDeId, int? limite, CancellationToken ct = default)
    {
        var n = Math.Clamp(limite ?? LimitePorDefecto, 1, LimiteMaximo);
        if (desde is { } d && hasta is { } h && d > h)
            throw new BusinessRuleException("El rango de fechas no es válido: «desde» es posterior a «hasta».");

        var q = db.EventosAuditoria.AsNoTracking().AsQueryable();
        if (desde is { } d1) q = q.Where(e => e.Fecha >= d1.ToUniversalTime());
        if (hasta is { } h1) q = q.Where(e => e.Fecha <= h1.ToUniversalTime());
        if (actorId is { } a) q = q.Where(e => e.ActorId == a);
        if (!string.IsNullOrWhiteSpace(accion)) q = q.Where(e => e.Accion == accion.Trim());
        // Paginación por clave (Id descendente): estable aunque se sigan agregando eventos mientras se navega.
        if (antesDeId is { } antes) q = q.Where(e => e.Id < antes);

        var filas = await q.OrderByDescending(e => e.Id).Take(n + 1).ToListAsync(ct);
        var hayMas = filas.Count > n;
        if (hayMas) filas.RemoveAt(n);

        var ids = filas.Where(e => e.ActorId != null).Select(e => e.ActorId!.Value).Distinct().ToList();
        var nombres = await db.Psicologos.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Nombre, ct);

        // Consultar la auditoría también queda registrado (sin los filtros usados).
        auditoria.Registrar(adminId, "ver_auditoria");
        await db.SaveChangesAsync(ct);

        return new PaginaAuditoriaDto(
            filas.Select(e => new EventoDto(e.Id, CitaService.Utc(e.Fecha), e.ActorId,
                e.ActorId is { } id ? nombres.GetValueOrDefault(id) : null, e.Contexto, e.Accion,
                e.EntidadTipo, e.EntidadId, e.Detalle, e.Ip)).ToList(),
            hayMas ? filas[^1].Id : null);
    }
}
