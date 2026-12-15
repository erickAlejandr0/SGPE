using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Abstractions;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Services;

public interface IExpedienteService
{
    Task<ExpedienteDto> ObtenerExpedienteAsync(int psicologoId, int pacienteId, CancellationToken ct = default);
    Task<EntradaDto> CrearEntradaAsync(int psicologoId, int pacienteId, EntradaRequest req, CancellationToken ct = default);
    Task<EntradaDto> ObtenerEntradaAsync(int psicologoId, int id, CancellationToken ct = default);
    Task<EntradaDto> ActualizarAsync(int psicologoId, int id, EntradaActualizarRequest req, CancellationToken ct = default);
    Task<EntradaDto> FirmarAsync(int psicologoId, int id, FirmarRequest req, CancellationToken ct = default);
    Task<EntradaDto> AnularAsync(int psicologoId, int id, AnularRequest req, CancellationToken ct = default);
    Task<List<VersionDto>> ListarVersionesAsync(int psicologoId, int id, CancellationToken ct = default);
    Task<VersionDto> ObtenerVersionAsync(int psicologoId, int id, int numero, CancellationToken ct = default);
    Task<EntradaDto> RestaurarAsync(int psicologoId, int id, int numero, RestaurarRequest req, CancellationToken ct = default);
    Task<VerificacionDto> VerificarAsync(int psicologoId, int id, CancellationToken ct = default);
}

/// <summary>
/// Expediente clínico con versiones inmutables: una entrada firmada nunca se modifica, cada corrección
/// agrega una versión nueva (con motivo) encadenada por hash a la anterior. No existe el borrado.
/// </summary>
public class ExpedienteService(IAppDbContext db, ICifradorExpediente cifrador, IAuditoria auditoria, TimeProvider reloj) : IExpedienteService
{
    private record Contenido(string Titulo, string Texto);

    // Fecha truncada a segundos: así el sello se recalcula igual tras ir y volver de la base de datos.
    private DateTime Ahora()
    {
        var t = reloj.GetUtcNow().UtcDateTime;
        return new DateTime(t.Ticks - t.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
    }

    // ---------- Contenido y sello ----------

    private static Contenido Limpiar(string titulo, string texto)
    {
        var c = new Contenido(titulo.Trim(), texto.Trim());
        if (c.Titulo.Length == 0 || c.Texto.Length == 0)
            throw new BusinessRuleException("El título y el texto son obligatorios.");
        return c;
    }

    private string Cifrar(Contenido c) => cifrador.Cifrar(JsonSerializer.Serialize(c));

    private Contenido Leer(EntradaVersion v) =>
        JsonSerializer.Deserialize<Contenido>(cifrador.Descifrar(v.ContenidoCifrado))!;

    private string Sello(EntradaVersion v) => cifrador.Sellar(JsonSerializer.Serialize(new object?[]
    {
        v.Numero, v.AutorId, v.Fecha.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
        v.Motivo, v.ContenidoCifrado, v.HashAnterior
    }));

    private EntradaVersion NuevaVersion(int numero, Contenido c, string? motivo, int autorId, string? hashAnterior)
    {
        var v = new EntradaVersion
        {
            Numero = numero, ContenidoCifrado = Cifrar(c), Motivo = motivo, AutorId = autorId,
            Fecha = Ahora(), HashAnterior = hashAnterior
        };
        v.Hash = Sello(v);
        return v;
    }

    // ---------- Mapeos ----------

    private EntradaDto ToDto(EntradaClinica e, int pacienteId, EntradaVersion v)
    {
        var c = Leer(v);
        return new EntradaDto(
            e.Id, pacienteId, e.Tipo.ToString(), e.CitaId, e.Estado.ToString(),
            e.VersionActual, e.Revision, c.Titulo, c.Texto,
            CitaService.Utc(e.CreadoEn), CitaService.Utc(v.Fecha),
            e.FirmadaEn is { } f ? CitaService.Utc(f) : null,
            e.AnuladaEn is { } a ? CitaService.Utc(a) : null,
            e.MotivoAnulacion, v.Motivo);
    }

    private EntradaDto ToDto(EntradaClinica e) =>
        ToDto(e, e.Expediente!.PacienteId, Vigente(e));

    private VersionDto ToDto(EntradaVersion v)
    {
        var c = Leer(v);
        return new VersionDto(v.Numero, c.Titulo, c.Texto, v.Motivo, v.AutorId, CitaService.Utc(v.Fecha), v.Hash);
    }

    private static EntradaVersion Vigente(EntradaClinica e) => e.Versiones.Single(v => v.Numero == e.VersionActual);

    // ---------- Carga y reglas comunes ----------

    private async Task<EntradaClinica> CargarAsync(int psicologoId, int id, CancellationToken ct) =>
        await db.Entradas.Include(e => e.Expediente).Include(e => e.Versiones)
            .FirstOrDefaultAsync(e => e.Id == id && e.PsicologoId == psicologoId, ct)
        ?? throw new NotFoundException("La entrada no existe.");

    private static void ExigirRevision(EntradaClinica e, int revisionBase)
    {
        if (e.Revision != revisionBase)
            throw new ConflictException("La entrada cambió mientras la editabas. Recárgala para ver la última versión.");
    }

    private static void ExigirNoAnulada(EntradaClinica e)
    {
        if (e.Estado == EstadoEntrada.Anulada)
            throw new BusinessRuleException("La entrada está anulada y no admite cambios.");
    }

    private async Task GuardarAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("La entrada cambió mientras la editabas. Recárgala para ver la última versión.");
        }
    }

    /// <summary>Registra una lectura (solo existe el evento, no hay otro cambio que lo guarde).</summary>
    private async Task RegistrarLecturaAsync(int psicologoId, string accion, string entidadTipo, int entidadId, CancellationToken ct)
    {
        auditoria.Registrar(psicologoId, accion, entidadTipo, entidadId);
        await db.SaveChangesAsync(ct);
    }

    // ---------- Operaciones ----------

    public async Task<ExpedienteDto> ObtenerExpedienteAsync(int psicologoId, int pacienteId, CancellationToken ct = default)
    {
        if (!await db.Pacientes.AnyAsync(p => p.Id == pacienteId && p.PsicologoId == psicologoId, ct))
            throw new NotFoundException("El paciente no existe.");

        // Solo se descifra la versión vigente de cada entrada.
        var filas = await db.Versiones.AsNoTracking()
            .Where(v => v.Entrada!.PsicologoId == psicologoId
                        && v.Entrada.Expediente!.PacienteId == pacienteId
                        && v.Numero == v.Entrada.VersionActual)
            .Select(v => new { Entrada = v.Entrada!, Version = v })
            .ToListAsync(ct);

        var entradas = filas
            .OrderByDescending(f => f.Entrada.CreadoEn).ThenByDescending(f => f.Entrada.Id)
            .Select(f => ToDto(f.Entrada, pacienteId, f.Version))
            .ToList();

        await RegistrarLecturaAsync(psicologoId, "ver_expediente", "Paciente", pacienteId, ct);
        return new ExpedienteDto(pacienteId, entradas);
    }

    public async Task<EntradaDto> CrearEntradaAsync(int psicologoId, int pacienteId, EntradaRequest req, CancellationToken ct = default)
    {
        if (!await db.Pacientes.AnyAsync(p => p.Id == pacienteId && p.PsicologoId == psicologoId, ct))
            throw new NotFoundException("El paciente no existe.");

        if (req.CitaId is { } citaId &&
            !await db.Citas.AnyAsync(c => c.Id == citaId && c.PsicologoId == psicologoId && c.PacienteId == pacienteId, ct))
            throw new BusinessRuleException("La cita indicada no corresponde a este paciente.");

        var contenido = Limpiar(req.Titulo, req.Texto);
        var ahora = Ahora();

        var expediente = await db.Expedientes
            .FirstOrDefaultAsync(x => x.PacienteId == pacienteId && x.PsicologoId == psicologoId, ct);
        if (expediente is null)
        {
            expediente = new Expediente { PacienteId = pacienteId, PsicologoId = psicologoId, CreadoEn = ahora };
            db.Expedientes.Add(expediente);
        }

        var entrada = new EntradaClinica
        {
            Expediente = expediente, PsicologoId = psicologoId, Tipo = req.Tipo, CitaId = req.CitaId,
            Estado = EstadoEntrada.Borrador, CreadoEn = ahora
        };
        entrada.Versiones.Add(NuevaVersion(1, contenido, null, psicologoId, null));
        db.Entradas.Add(entrada);
        await db.SaveChangesAsync(ct);

        auditoria.Registrar(psicologoId, "crear_entrada", "Entrada", entrada.Id, entrada.Tipo.ToString());
        await db.SaveChangesAsync(ct);
        return ToDto(entrada);
    }

    public async Task<EntradaDto> ObtenerEntradaAsync(int psicologoId, int id, CancellationToken ct = default)
    {
        var e = await CargarAsync(psicologoId, id, ct);
        var dto = ToDto(e);
        await RegistrarLecturaAsync(psicologoId, "ver_entrada", "Entrada", e.Id, ct);
        return dto;
    }

    public async Task<EntradaDto> ActualizarAsync(int psicologoId, int id, EntradaActualizarRequest req, CancellationToken ct = default)
    {
        var e = await CargarAsync(psicologoId, id, ct);
        ExigirRevision(e, req.RevisionBase);
        ExigirNoAnulada(e);
        var contenido = Limpiar(req.Titulo, req.Texto);
        var actual = Vigente(e);

        if (e.Estado == EstadoEntrada.Borrador)
        {
            // El borrador se edita en el sitio: aún no hay nada que preservar.
            actual.ContenidoCifrado = Cifrar(contenido);
            actual.Fecha = Ahora();
            actual.Hash = Sello(actual);
        }
        else
        {
            var motivo = req.Motivo?.Trim();
            if (string.IsNullOrEmpty(motivo))
                throw new BusinessRuleException("Indica el motivo de la corrección: la entrada ya está firmada.");
            if (Leer(actual) == contenido)
                throw new BusinessRuleException("No hay cambios que guardar.");

            e.Versiones.Add(NuevaVersion(e.VersionActual + 1, contenido, motivo, psicologoId, actual.Hash));
            e.VersionActual++;
            auditoria.Registrar(psicologoId, "corregir_entrada", "Entrada", e.Id, $"versión {e.VersionActual}");
        }

        e.Revision++;
        await GuardarAsync(ct);
        return ToDto(e);
    }

    public async Task<EntradaDto> FirmarAsync(int psicologoId, int id, FirmarRequest req, CancellationToken ct = default)
    {
        var e = await CargarAsync(psicologoId, id, ct);
        ExigirRevision(e, req.RevisionBase);
        if (e.Estado != EstadoEntrada.Borrador)
            throw new BusinessRuleException(e.Estado == EstadoEntrada.Firmada
                ? "La entrada ya está firmada."
                : "La entrada está anulada y no se puede firmar.");

        e.Estado = EstadoEntrada.Firmada;
        e.FirmadaEn = Ahora();
        e.Revision++;
        auditoria.Registrar(psicologoId, "firmar_entrada", "Entrada", e.Id);
        await GuardarAsync(ct);
        return ToDto(e);
    }

    public async Task<EntradaDto> AnularAsync(int psicologoId, int id, AnularRequest req, CancellationToken ct = default)
    {
        var e = await CargarAsync(psicologoId, id, ct);
        ExigirRevision(e, req.RevisionBase);
        ExigirNoAnulada(e);
        var motivo = req.Motivo?.Trim();
        if (string.IsNullOrEmpty(motivo))
            throw new BusinessRuleException("Indica el motivo de la anulación.");

        e.Estado = EstadoEntrada.Anulada;
        e.AnuladaEn = Ahora();
        e.MotivoAnulacion = motivo;
        e.Revision++;
        auditoria.Registrar(psicologoId, "anular_entrada", "Entrada", e.Id);
        await GuardarAsync(ct);
        return ToDto(e);
    }

    public async Task<List<VersionDto>> ListarVersionesAsync(int psicologoId, int id, CancellationToken ct = default)
    {
        var e = await CargarAsync(psicologoId, id, ct);
        var lista = e.Versiones.OrderBy(v => v.Numero).Select(ToDto).ToList();
        await RegistrarLecturaAsync(psicologoId, "ver_versiones", "Entrada", e.Id, ct);
        return lista;
    }

    public async Task<VersionDto> ObtenerVersionAsync(int psicologoId, int id, int numero, CancellationToken ct = default)
    {
        var e = await CargarAsync(psicologoId, id, ct);
        var v = e.Versiones.FirstOrDefault(x => x.Numero == numero)
                ?? throw new NotFoundException("La versión no existe.");
        var dto = ToDto(v);
        await RegistrarLecturaAsync(psicologoId, "ver_versiones", "Entrada", e.Id, ct);
        return dto;
    }

    public async Task<EntradaDto> RestaurarAsync(int psicologoId, int id, int numero, RestaurarRequest req, CancellationToken ct = default)
    {
        var e = await CargarAsync(psicologoId, id, ct);
        ExigirRevision(e, req.RevisionBase);
        ExigirNoAnulada(e);
        if (e.Estado != EstadoEntrada.Firmada)
            throw new BusinessRuleException("Solo se restauran versiones de entradas firmadas; el borrador se edita directamente.");

        var origen = e.Versiones.FirstOrDefault(x => x.Numero == numero)
                     ?? throw new NotFoundException("La versión no existe.");
        if (numero == e.VersionActual)
            throw new BusinessRuleException("Esa ya es la versión vigente.");

        var motivo = string.IsNullOrWhiteSpace(req.Motivo) ? $"Restaurada desde la versión {numero}" : req.Motivo.Trim();
        e.Versiones.Add(NuevaVersion(e.VersionActual + 1, Leer(origen), motivo, psicologoId, Vigente(e).Hash));
        e.VersionActual++;
        e.Revision++;
        auditoria.Registrar(psicologoId, "restaurar_version", "Entrada", e.Id, $"versión {numero} → {e.VersionActual}");
        await GuardarAsync(ct);
        return ToDto(e);
    }

    public async Task<VerificacionDto> VerificarAsync(int psicologoId, int id, CancellationToken ct = default)
    {
        var e = await CargarAsync(psicologoId, id, ct);
        var versiones = e.Versiones.OrderBy(v => v.Numero).ToList();

        if (versiones.Count != e.VersionActual || versiones.Where((v, i) => v.Numero != i + 1).Any())
            return new VerificacionDto(false, versiones.Count, null,
                "Faltan versiones: el historial no está completo.");

        string? anterior = null;
        foreach (var v in versiones)
        {
            var valida = v.HashAnterior == anterior && v.Hash == Sello(v) && PuedeDescifrar(v);
            if (!valida)
                return new VerificacionDto(false, v.Numero, v.Numero,
                    $"La versión {v.Numero} no coincide con su sello: el contenido fue alterado fuera de la aplicación.");
            anterior = v.Hash;
        }
        return new VerificacionDto(true, versiones.Count, null, "Historial íntegro: ninguna versión fue alterada.");
    }

    private bool PuedeDescifrar(EntradaVersion v)
    {
        try { Leer(v); return true; }
        catch (Exception ex) when (ex is CryptographicException or FormatException or JsonException) { return false; }
    }
}
