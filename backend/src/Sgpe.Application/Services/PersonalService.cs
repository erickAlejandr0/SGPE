using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Abstractions;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Services;

public interface IPersonalService
{
    Task<List<PersonalDto>> ListarAsync(int actorId, CancellationToken ct = default);
    Task<CredencialDto> CrearAsync(int actorId, PersonalRequest req, CancellationToken ct = default);
    Task<PersonalDto> ActualizarAsync(int actorId, int id, PersonalActualizarRequest req, CancellationToken ct = default);
    Task<PersonalDto> CambiarRolesAsync(int actorId, int id, RolesRequest req, CancellationToken ct = default);
    Task<PersonalDto> CambiarActivoAsync(int actorId, int id, ActivoRequest req, CancellationToken ct = default);
    Task<CredencialDto> RestablecerPasswordAsync(int actorId, int id, CancellationToken ct = default);
    Task<List<EventoDto>> HistorialAsync(int actorId, int id, CancellationToken ct = default);
}

/// <summary>Gestión del personal: la directora crea las cuentas, entrega credenciales y decide qué rol tiene cada quien.</summary>
public class PersonalService(IAppDbContext db, IPasswordHasher hasher, IPasswordGenerator generador, IAuditoria auditoria) : IPersonalService
{
    /// <summary>Acciones de auditoría que forman el historial de una cuenta.</summary>
    private static readonly string[] AccionesDeCuenta =
    [
        "crear_cuenta", "editar_cuenta", "cambiar_roles", "activar_cuenta", "desactivar_cuenta",
        "restablecer_password", "cambiar_password", "cuenta_bloqueada"
    ];

    // ---------- Utilidades ----------

    private static PersonalDto ToDto(Psicologo p, int pacientes) =>
        new(p.Id, p.Nombre, p.Email, p.Roles.Nombres(), p.Activo, p.DebeCambiarPassword, p.UltimoLoginEn, p.CreadoEn, pacientes);

    private async Task<PersonalDto> ToDtoAsync(Psicologo p, CancellationToken ct) =>
        ToDto(p, await db.Pacientes.CountAsync(x => x.PsicologoId == p.Id, ct));

    private async Task<Psicologo> BuscarAsync(int id, CancellationToken ct) =>
        await db.Psicologos.FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundException("La cuenta no existe.");

    private static Rol CombinarRoles(Rol[] roles)
    {
        var combinados = roles.Aggregate(Rol.Ninguno, (acc, r) => acc | r);
        if (combinados == Rol.Ninguno) throw new BusinessRuleException("Asigna al menos un rol.");
        return combinados;
    }

    private async Task ExigirOtroAdminActivoAsync(int id, CancellationToken ct)
    {
        if (!await db.Psicologos.AnyAsync(p => p.Id != id && p.Activo && p.Roles.HasFlag(Rol.Admin), ct))
            throw new BusinessRuleException("Debe quedar al menos un administrador activo.");
    }

    private async Task ExigirCorreoLibreAsync(string email, int? excluirId, CancellationToken ct)
    {
        if (await db.Psicologos.AnyAsync(p => p.Email == email && p.Id != excluirId, ct))
            throw new ConflictException("Ya existe una cuenta con ese correo.");
    }

    // ---------- Operaciones ----------

    public async Task<List<PersonalDto>> ListarAsync(int actorId, CancellationToken ct = default)
    {
        var filas = await db.Psicologos.AsNoTracking().OrderBy(p => p.Nombre)
            .Select(p => new { Cuenta = p, Pacientes = db.Pacientes.Count(x => x.PsicologoId == p.Id) })
            .ToListAsync(ct);

        auditoria.Registrar(actorId, "listar_personal");
        await db.SaveChangesAsync(ct);
        return filas.Select(f => ToDto(f.Cuenta, f.Pacientes)).ToList();
    }

    public async Task<CredencialDto> CrearAsync(int actorId, PersonalRequest req, CancellationToken ct = default)
    {
        var roles = CombinarRoles(req.Roles);
        var email = req.Email.Trim().ToLowerInvariant();
        await ExigirCorreoLibreAsync(email, null, ct);

        var temporal = generador.Generar();
        var cuenta = new Psicologo
        {
            Nombre = req.Nombre.Trim(), Email = email, PasswordHash = hasher.Hash(temporal),
            Roles = roles, DebeCambiarPassword = true, CreadoPor = actorId
        };
        db.Psicologos.Add(cuenta);
        await db.SaveChangesAsync(ct);

        auditoria.Registrar(actorId, "crear_cuenta", "Cuenta", cuenta.Id, string.Join(", ", roles.Nombres()));
        await db.SaveChangesAsync(ct);
        return new CredencialDto(ToDto(cuenta, 0), temporal);
    }

    public async Task<PersonalDto> ActualizarAsync(int actorId, int id, PersonalActualizarRequest req, CancellationToken ct = default)
    {
        var cuenta = await BuscarAsync(id, ct);
        var email = req.Email.Trim().ToLowerInvariant();
        await ExigirCorreoLibreAsync(email, id, ct);

        cuenta.Nombre = req.Nombre.Trim();
        cuenta.Email = email;
        auditoria.Registrar(actorId, "editar_cuenta", "Cuenta", id);
        await db.SaveChangesAsync(ct);
        return await ToDtoAsync(cuenta, ct);
    }

    public async Task<PersonalDto> CambiarRolesAsync(int actorId, int id, RolesRequest req, CancellationToken ct = default)
    {
        var cuenta = await BuscarAsync(id, ct);
        var nuevos = CombinarRoles(req.Roles);
        var quitaAdmin = cuenta.Roles.HasFlag(Rol.Admin) && !nuevos.HasFlag(Rol.Admin);

        if (quitaAdmin)
        {
            if (id == actorId)
                throw new BusinessRuleException("No puedes quitarte tu propio rol de administrador.");
            if (cuenta.Activo) await ExigirOtroAdminActivoAsync(id, ct);
        }

        var antes = string.Join(", ", cuenta.Roles.Nombres());
        cuenta.Roles = nuevos;
        auditoria.Registrar(actorId, "cambiar_roles", "Cuenta", id, $"{antes} → {string.Join(", ", nuevos.Nombres())}");
        await db.SaveChangesAsync(ct);
        return await ToDtoAsync(cuenta, ct);
    }

    public async Task<PersonalDto> CambiarActivoAsync(int actorId, int id, ActivoRequest req, CancellationToken ct = default)
    {
        var cuenta = await BuscarAsync(id, ct);

        if (!req.Activo)
        {
            if (id == actorId) throw new BusinessRuleException("No puedes desactivar tu propia cuenta.");
            if (cuenta.Roles.HasFlag(Rol.Admin) && cuenta.Activo) await ExigirOtroAdminActivoAsync(id, ct);
        }

        cuenta.Activo = req.Activo;
        if (req.Activo)
        {
            // Reactivar también la desbloquea.
            cuenta.BloqueadoHasta = null;
            cuenta.IntentosFallidos = 0;
        }
        auditoria.Registrar(actorId, req.Activo ? "activar_cuenta" : "desactivar_cuenta", "Cuenta", id);
        await db.SaveChangesAsync(ct);
        return await ToDtoAsync(cuenta, ct);
    }

    public async Task<CredencialDto> RestablecerPasswordAsync(int actorId, int id, CancellationToken ct = default)
    {
        if (id == actorId)
            throw new BusinessRuleException("Para cambiar tu propia contraseña usa «Cambiar contraseña».");
        var cuenta = await BuscarAsync(id, ct);

        var temporal = generador.Generar();
        cuenta.PasswordHash = hasher.Hash(temporal);
        cuenta.DebeCambiarPassword = true;
        cuenta.BloqueadoHasta = null;
        cuenta.IntentosFallidos = 0;
        auditoria.Registrar(actorId, "restablecer_password", "Cuenta", id);
        await db.SaveChangesAsync(ct);
        return new CredencialDto(await ToDtoAsync(cuenta, ct), temporal);
    }

    public async Task<List<EventoDto>> HistorialAsync(int actorId, int id, CancellationToken ct = default)
    {
        await BuscarAsync(id, ct);
        var eventos = await db.EventosAuditoria.AsNoTracking()
            .Where(e => e.EntidadTipo == "Cuenta" && e.EntidadId == id && AccionesDeCuenta.Contains(e.Accion))
            .OrderByDescending(e => e.Id).Take(200)
            .ToListAsync(ct);

        var ids = eventos.Where(e => e.ActorId != null).Select(e => e.ActorId!.Value).Distinct().ToList();
        var nombres = await db.Psicologos.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Nombre, ct);

        return eventos.Select(e => new EventoDto(
            e.Id, CitaService.Utc(e.Fecha), e.ActorId, e.ActorId is { } a ? nombres.GetValueOrDefault(a) : null,
            e.Contexto, e.Accion, e.EntidadTipo, e.EntidadId, e.Detalle, e.Ip)).ToList();
    }
}
