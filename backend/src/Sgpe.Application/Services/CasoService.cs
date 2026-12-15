using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Abstractions;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Services;

public interface ICasoService
{
    // Lado del psicólogo (solo sus propios casos)
    Task<CasoDetalleDto> ElevarAsync(int psicologoId, ElevarCasoRequest req, CancellationToken ct = default);
    Task<List<CasoDto>> ListarMisCasosAsync(int psicologoId, CancellationToken ct = default);
    Task<CasoDetalleDto> ObtenerMioAsync(int psicologoId, int id, CancellationToken ct = default);
    Task<CasoDetalleDto> AgregarNotaMiaAsync(int psicologoId, int id, CasoNotaRequest req, CancellationToken ct = default);

    // Lado de administración (todos los casos)
    Task<List<CasoDto>> ListarAsync(int adminId, EstadoCaso? estado, UrgenciaCaso? urgencia, int? psicologoId, CancellationToken ct = default);
    Task<CasoDetalleDto> ObtenerAsync(int adminId, int id, CancellationToken ct = default);
    Task<CasoDetalleDto> ProgramarReunionAsync(int adminId, int id, CasoReunionRequest req, CancellationToken ct = default);
    Task<CasoDetalleDto> CambiarEstadoAsync(int adminId, int id, CasoEstadoRequest req, CancellationToken ct = default);
    Task<CasoDetalleDto> CerrarAsync(int adminId, int id, CasoCerrarRequest req, CancellationToken ct = default);
    Task<CasoDetalleDto> AgregarNotaAsync(int adminId, int id, CasoNotaRequest req, CancellationToken ct = default);
}

/// <summary>
/// Casos que un psicólogo eleva a la dirección. El sistema da trazabilidad (quién, cuándo, qué se decidió),
/// pero el contenido de la consulta se conversa en persona: aquí solo hay datos administrativos.
/// </summary>
public class CasoService(IAppDbContext db, IAuditoria auditoria, TimeProvider reloj) : ICasoService
{
    // ---------- Consultas y mapeo ----------

    private IQueryable<CasoElevado> Consulta() =>
        db.Casos.Include(c => c.Paciente).Include(c => c.Psicologo).Include(c => c.Eventos);

    private static CasoDto ToDto(CasoElevado c) => new(
        c.Id, c.PacienteId, $"{c.Paciente!.Nombre} {c.Paciente.Apellido}".Trim(), c.PsicologoId, c.Psicologo!.Nombre,
        c.Motivo.ToString(), c.Urgencia.ToString(), c.Asunto, c.Estado.ToString(), c.Autogestionado,
        c.ReunionEn is { } r ? CitaService.Utc(r) : null, c.Resultado?.ToString(), c.Revision,
        CitaService.Utc(c.CreadoEn), c.CerradoEn is { } ce ? CitaService.Utc(ce) : null,
        CitaService.Utc(c.Eventos.Count == 0 ? c.CreadoEn : c.Eventos.Max(e => e.Fecha)));

    private async Task<CasoDetalleDto> DetalleAsync(CasoElevado c, CancellationToken ct)
    {
        var ids = c.Eventos.Select(e => e.ActorId).Distinct().ToList();
        var nombres = await db.Psicologos.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Nombre, ct);
        var eventos = c.Eventos.OrderBy(e => e.Fecha).ThenBy(e => e.Id)
            .Select(e => new CasoEventoDto(e.Id, CitaService.Utc(e.Fecha), e.ActorId,
                nombres.GetValueOrDefault(e.ActorId, "—"), e.Tipo.ToString(), e.Texto))
            .ToList();
        return new CasoDetalleDto(ToDto(c), eventos);
    }

    private async Task<CasoElevado> BuscarAsync(int id, int? soloDelPsicologo, CancellationToken ct)
    {
        var caso = await Consulta().FirstOrDefaultAsync(c => c.Id == id && (soloDelPsicologo == null || c.PsicologoId == soloDelPsicologo), ct);
        // Para un psicólogo, el caso de otro "no existe": no se revela que el id es válido.
        return caso ?? throw new NotFoundException("El caso no existe.");
    }

    private void AgregarEvento(CasoElevado caso, int actorId, TipoEventoCaso tipo, string? texto)
    {
        var evento = new CasoEvento { Caso = caso, Fecha = reloj.GetUtcNow().UtcDateTime, ActorId = actorId, Tipo = tipo, Texto = texto };
        caso.Eventos.Add(evento);
        db.CasoEventos.Add(evento);
    }

    private static void ExigirRevision(CasoElevado caso, int revision)
    {
        if (caso.Revision != revision)
            throw new ConflictException("El caso cambió mientras lo editabas. Recarga e inténtalo de nuevo.");
    }

    private static void ExigirAbierto(CasoElevado caso)
    {
        if (caso.Estado == EstadoCaso.Cerrado)
            throw new BusinessRuleException("El caso está cerrado. Solo la dirección puede reabrirlo.");
    }

    private async Task GuardarAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("El caso cambió mientras lo editabas. Recarga e inténtalo de nuevo.");
        }
    }

    // ---------- Psicólogo ----------

    public async Task<CasoDetalleDto> ElevarAsync(int psicologoId, ElevarCasoRequest req, CancellationToken ct = default)
    {
        var paciente = await db.Pacientes.FirstOrDefaultAsync(p => p.Id == req.PacienteId && p.PsicologoId == psicologoId, ct)
                       ?? throw new NotFoundException("El paciente no existe.");
        var esAdmin = await db.Psicologos.AnyAsync(p => p.Id == psicologoId && p.Roles.HasFlag(Rol.Admin), ct);

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var caso = new CasoElevado
        {
            PacienteId = paciente.Id, PsicologoId = psicologoId, Motivo = req.Motivo, Urgencia = req.Urgencia,
            Asunto = req.Asunto.Trim(), Autogestionado = esAdmin, CreadoEn = ahora
        };
        db.Casos.Add(caso);
        AgregarEvento(caso, psicologoId, TipoEventoCaso.Creado, null);
        await db.SaveChangesAsync(ct);

        auditoria.Registrar(psicologoId, "elevar_caso", "Caso", caso.Id, $"{req.Motivo} / {req.Urgencia}");
        await db.SaveChangesAsync(ct);
        return await DetalleAsync(await BuscarAsync(caso.Id, psicologoId, ct), ct);
    }

    public async Task<List<CasoDto>> ListarMisCasosAsync(int psicologoId, CancellationToken ct = default)
    {
        var casos = await Consulta().AsNoTracking().Where(c => c.PsicologoId == psicologoId).ToListAsync(ct);
        return casos.OrderByDescending(c => c.CreadoEn).Select(ToDto).ToList();
    }

    public async Task<CasoDetalleDto> ObtenerMioAsync(int psicologoId, int id, CancellationToken ct = default) =>
        await DetalleAsync(await BuscarAsync(id, psicologoId, ct), ct);

    public async Task<CasoDetalleDto> AgregarNotaMiaAsync(int psicologoId, int id, CasoNotaRequest req, CancellationToken ct = default)
    {
        var caso = await BuscarAsync(id, psicologoId, ct);
        return await NotaAsync(caso, psicologoId, req, ct);
    }

    private async Task<CasoDetalleDto> NotaAsync(CasoElevado caso, int actorId, CasoNotaRequest req, CancellationToken ct)
    {
        ExigirAbierto(caso);
        // Una nota no cambia el estado, así que no mueve la revisión: no invalida lo que otro esté editando.
        AgregarEvento(caso, actorId, TipoEventoCaso.Nota, req.Texto.Trim());
        auditoria.Registrar(actorId, "nota_caso", "Caso", caso.Id);
        await GuardarAsync(ct);
        return await DetalleAsync(caso, ct);
    }

    // ---------- Administración ----------

    public async Task<List<CasoDto>> ListarAsync(int adminId, EstadoCaso? estado, UrgenciaCaso? urgencia, int? psicologoId, CancellationToken ct = default)
    {
        var q = Consulta().AsNoTracking().AsQueryable();
        if (estado is { } e) q = q.Where(c => c.Estado == e);
        if (urgencia is { } u) q = q.Where(c => c.Urgencia == u);
        if (psicologoId is { } p) q = q.Where(c => c.PsicologoId == p);
        var casos = await q.ToListAsync(ct);

        auditoria.Registrar(adminId, "listar_casos");
        await db.SaveChangesAsync(ct);

        // Primero lo abierto y urgente; dentro de eso, lo más antiguo.
        return casos
            .OrderBy(c => c.Estado == EstadoCaso.Cerrado)
            .ThenByDescending(c => c.Urgencia)
            .ThenBy(c => c.CreadoEn)
            .Select(ToDto).ToList();
    }

    public async Task<CasoDetalleDto> ObtenerAsync(int adminId, int id, CancellationToken ct = default)
    {
        var caso = await BuscarAsync(id, null, ct);

        // La primera vez que alguien distinto de quien lo elevó lo abre, queda constancia de que se vio.
        if (caso.PsicologoId != adminId && caso.Eventos.All(e => e.Tipo != TipoEventoCaso.Visto))
            AgregarEvento(caso, adminId, TipoEventoCaso.Visto, null);

        auditoria.Registrar(adminId, "ver_caso", "Caso", id);
        await db.SaveChangesAsync(ct);
        return await DetalleAsync(caso, ct);
    }

    public async Task<CasoDetalleDto> ProgramarReunionAsync(int adminId, int id, CasoReunionRequest req, CancellationToken ct = default)
    {
        var caso = await BuscarAsync(id, null, ct);
        ExigirAbierto(caso);
        ExigirRevision(caso, req.Revision);

        caso.ReunionEn = DateTime.SpecifyKind(req.Fecha.ToUniversalTime(), DateTimeKind.Utc);
        caso.Estado = EstadoCaso.ReunionProgramada;
        caso.Revision++;
        AgregarEvento(caso, adminId, TipoEventoCaso.ReunionProgramada, string.IsNullOrWhiteSpace(req.Texto) ? null : req.Texto.Trim());
        auditoria.Registrar(adminId, "programar_reunion_caso", "Caso", id);
        await GuardarAsync(ct);
        return await DetalleAsync(caso, ct);
    }

    public async Task<CasoDetalleDto> CambiarEstadoAsync(int adminId, int id, CasoEstadoRequest req, CancellationToken ct = default)
    {
        var caso = await BuscarAsync(id, null, ct);
        ExigirRevision(caso, req.Revision);
        var texto = string.IsNullOrWhiteSpace(req.Texto) ? null : req.Texto.Trim();

        if (req.Estado == EstadoCaso.EnSeguimiento)
        {
            ExigirAbierto(caso);
            caso.Estado = EstadoCaso.EnSeguimiento;
            AgregarEvento(caso, adminId, TipoEventoCaso.EstadoCambiado, texto ?? "En seguimiento");
        }
        else if (req.Estado == EstadoCaso.Abierto && caso.Estado == EstadoCaso.Cerrado)
        {
            caso.Estado = EstadoCaso.Abierto;
            caso.Resultado = null;
            caso.CerradoEn = null;
            AgregarEvento(caso, adminId, TipoEventoCaso.Reabierto, texto);
        }
        else
            throw new BusinessRuleException("Cambio de estado no permitido. Para cerrar usa «Cerrar» y para agendar, «Programar reunión».");

        caso.Revision++;
        auditoria.Registrar(adminId, "cambiar_estado_caso", "Caso", id, caso.Estado.ToString());
        await GuardarAsync(ct);
        return await DetalleAsync(caso, ct);
    }

    public async Task<CasoDetalleDto> CerrarAsync(int adminId, int id, CasoCerrarRequest req, CancellationToken ct = default)
    {
        var caso = await BuscarAsync(id, null, ct);
        ExigirAbierto(caso);
        ExigirRevision(caso, req.Revision);

        caso.Estado = EstadoCaso.Cerrado;
        caso.Resultado = req.Resultado;
        caso.CerradoEn = reloj.GetUtcNow().UtcDateTime;
        caso.Revision++;
        AgregarEvento(caso, adminId, TipoEventoCaso.Cerrado,
            string.IsNullOrWhiteSpace(req.Texto) ? req.Resultado.ToString() : $"{req.Resultado}: {req.Texto.Trim()}");
        auditoria.Registrar(adminId, "cerrar_caso", "Caso", id, req.Resultado.ToString());
        await GuardarAsync(ct);
        return await DetalleAsync(caso, ct);
    }

    public async Task<CasoDetalleDto> AgregarNotaAsync(int adminId, int id, CasoNotaRequest req, CancellationToken ct = default) =>
        await NotaAsync(await BuscarAsync(id, null, ct), adminId, req, ct);
}
