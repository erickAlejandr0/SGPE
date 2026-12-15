using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Abstractions;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Services;

public interface IPacienteService
{
    Task<List<PacienteDto>> ListarAsync(int psicologoId, string? q, bool soloActivos, CancellationToken ct = default);
    Task<PacienteDto> ObtenerAsync(int psicologoId, int id, CancellationToken ct = default);
    Task<PacienteDto> CrearAsync(int psicologoId, PacienteRequest req, CancellationToken ct = default);
    Task<PacienteDto> ActualizarAsync(int psicologoId, int id, PacienteRequest req, CancellationToken ct = default);
    Task EliminarAsync(int psicologoId, int id, CancellationToken ct = default);
}

public class PacienteService(IAppDbContext db, IAuditoria auditoria) : IPacienteService
{
    private static PacienteDto ToDto(Paciente p) =>
        new(p.Id, p.Nombre, p.Apellido, p.Email, p.Telefono, p.FechaNacimiento, p.Motivo, p.Activo);

    private static string? Limpio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static void Aplicar(Paciente p, PacienteRequest r)
    {
        p.Nombre = r.Nombre.Trim();
        p.Apellido = r.Apellido.Trim();
        p.Email = Limpio(r.Email);
        p.Telefono = Limpio(r.Telefono);
        p.FechaNacimiento = r.FechaNacimiento;
        p.Motivo = Limpio(r.Motivo);
        p.Activo = r.Activo;
    }

    private Task<Paciente?> BuscarAsync(int psicologoId, int id, CancellationToken ct) =>
        db.Pacientes.FirstOrDefaultAsync(x => x.Id == id && x.PsicologoId == psicologoId, ct);

    public async Task<List<PacienteDto>> ListarAsync(int psicologoId, string? q, bool soloActivos, CancellationToken ct = default)
    {
        var query = db.Pacientes.AsNoTracking().Where(p => p.PsicologoId == psicologoId);
        if (soloActivos) query = query.Where(p => p.Activo);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim().ToLower();
            query = query.Where(p => (p.Nombre + " " + p.Apellido).ToLower().Contains(t));
        }
        var lista = await query.OrderBy(p => p.Apellido).ThenBy(p => p.Nombre).ToListAsync(ct);
        return lista.Select(ToDto).ToList();
    }

    public async Task<PacienteDto> ObtenerAsync(int psicologoId, int id, CancellationToken ct = default) =>
        ToDto(await BuscarAsync(psicologoId, id, ct) ?? throw new NotFoundException("El paciente no existe."));

    public async Task<PacienteDto> CrearAsync(int psicologoId, PacienteRequest req, CancellationToken ct = default)
    {
        var p = new Paciente { PsicologoId = psicologoId };
        Aplicar(p, req);
        db.Pacientes.Add(p);
        await db.SaveChangesAsync(ct);
        auditoria.Registrar(psicologoId, "crear_paciente", "Paciente", p.Id);
        await db.SaveChangesAsync(ct);
        return ToDto(p);
    }

    public async Task<PacienteDto> ActualizarAsync(int psicologoId, int id, PacienteRequest req, CancellationToken ct = default)
    {
        var p = await BuscarAsync(psicologoId, id, ct) ?? throw new NotFoundException("El paciente no existe.");
        Aplicar(p, req);
        auditoria.Registrar(psicologoId, "editar_paciente", "Paciente", p.Id);
        await db.SaveChangesAsync(ct);
        return ToDto(p);
    }

    public async Task EliminarAsync(int psicologoId, int id, CancellationToken ct = default)
    {
        var p = await BuscarAsync(psicologoId, id, ct) ?? throw new NotFoundException("El paciente no existe.");
        if (await db.Expedientes.AnyAsync(x => x.PacienteId == id, ct) || await db.Casos.AnyAsync(x => x.PacienteId == id, ct))
            throw new ConflictException("El paciente tiene expediente clínico o casos registrados y no puede eliminarse; márcalo como inactivo.");
        auditoria.Registrar(psicologoId, "eliminar_paciente", "Paciente", p.Id);
        db.Pacientes.Remove(p); // sus citas se eliminan en cascada
        await db.SaveChangesAsync(ct);
    }
}
