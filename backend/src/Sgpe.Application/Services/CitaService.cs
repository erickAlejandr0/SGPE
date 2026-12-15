using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Abstractions;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Services;

public interface ICitaService
{
    Task<List<CitaDto>> ListarAsync(int psicologoId, DateTime? desde, DateTime? hasta, int? pacienteId, CancellationToken ct = default);
    Task<CitaDto> ObtenerAsync(int psicologoId, int id, CancellationToken ct = default);
    Task<CitaDto> CrearAsync(int psicologoId, CitaRequest req, CancellationToken ct = default);
    Task<CitaDto> ActualizarAsync(int psicologoId, int id, CitaRequest req, CancellationToken ct = default);
    Task EliminarAsync(int psicologoId, int id, CancellationToken ct = default);
}

public class CitaService(IAppDbContext db) : ICitaService
{
    internal static CitaDto ToDto(Cita c) =>
        new(c.Id, c.PacienteId, c.Paciente is null ? "" : $"{c.Paciente.Nombre} {c.Paciente.Apellido}",
            DateTime.SpecifyKind(c.Inicio, DateTimeKind.Utc), c.DuracionMin, c.Estado.ToString(), c.Notas);

    internal static DateTime Utc(DateTime d) =>
        d.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(d, DateTimeKind.Utc) : d.ToUniversalTime();

    private async Task ValidarPacienteAsync(int psicologoId, int pacienteId, CancellationToken ct)
    {
        if (!await db.Pacientes.AnyAsync(p => p.Id == pacienteId && p.PsicologoId == psicologoId, ct))
            throw new BusinessRuleException("El paciente no existe.");
    }

    public async Task<List<CitaDto>> ListarAsync(int psicologoId, DateTime? desde, DateTime? hasta, int? pacienteId, CancellationToken ct = default)
    {
        var query = db.Citas.AsNoTracking().Include(c => c.Paciente).Where(c => c.PsicologoId == psicologoId);
        if (desde is not null) { var d = Utc(desde.Value); query = query.Where(c => c.Inicio >= d); }
        if (hasta is not null) { var h = Utc(hasta.Value); query = query.Where(c => c.Inicio < h); }
        if (pacienteId is not null) query = query.Where(c => c.PacienteId == pacienteId);
        var lista = await query.OrderBy(c => c.Inicio).ToListAsync(ct);
        return lista.Select(ToDto).ToList();
    }

    public async Task<CitaDto> ObtenerAsync(int psicologoId, int id, CancellationToken ct = default)
    {
        var c = await db.Citas.AsNoTracking().Include(x => x.Paciente)
                    .FirstOrDefaultAsync(x => x.Id == id && x.PsicologoId == psicologoId, ct)
                ?? throw new NotFoundException("La cita no existe.");
        return ToDto(c);
    }

    public async Task<CitaDto> CrearAsync(int psicologoId, CitaRequest req, CancellationToken ct = default)
    {
        await ValidarPacienteAsync(psicologoId, req.PacienteId, ct);
        var c = new Cita
        {
            PsicologoId = psicologoId,
            PacienteId = req.PacienteId,
            Inicio = Utc(req.Inicio),
            DuracionMin = req.DuracionMin,
            Estado = req.Estado,
            Notas = req.Notas
        };
        db.Citas.Add(c);
        await db.SaveChangesAsync(ct);
        return await ObtenerAsync(psicologoId, c.Id, ct);
    }

    public async Task<CitaDto> ActualizarAsync(int psicologoId, int id, CitaRequest req, CancellationToken ct = default)
    {
        var c = await db.Citas.FirstOrDefaultAsync(x => x.Id == id && x.PsicologoId == psicologoId, ct)
                ?? throw new NotFoundException("La cita no existe.");
        await ValidarPacienteAsync(psicologoId, req.PacienteId, ct);

        c.PacienteId = req.PacienteId;
        c.Inicio = Utc(req.Inicio);
        c.DuracionMin = req.DuracionMin;
        c.Estado = req.Estado;
        c.Notas = req.Notas;
        await db.SaveChangesAsync(ct);
        return await ObtenerAsync(psicologoId, id, ct);
    }

    public async Task EliminarAsync(int psicologoId, int id, CancellationToken ct = default)
    {
        var c = await db.Citas.FirstOrDefaultAsync(x => x.Id == id && x.PsicologoId == psicologoId, ct)
                ?? throw new NotFoundException("La cita no existe.");
        db.Citas.Remove(c);
        await db.SaveChangesAsync(ct);
    }
}
