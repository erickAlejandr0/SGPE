using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Abstractions;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Services;

public interface IAuthService
{
    Task<AuthResponse> RegistrarAsync(RegisterRequest req, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest req, CancellationToken ct = default);
    Task<PsicologoDto> ObtenerAsync(int psicologoId, CancellationToken ct = default);
    Task<AuthResponse> CambiarPasswordAsync(int psicologoId, CambiarPasswordRequest req, CancellationToken ct = default);
}

public class AuthService(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens, IAuditoria auditoria, TimeProvider reloj) : IAuthService
{
    public const int MaxIntentosFallidos = 5;
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);

    public async Task<AuthResponse> RegistrarAsync(RegisterRequest req, CancellationToken ct = default)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (await db.Psicologos.AnyAsync(p => p.Email == email, ct))
            throw new ConflictException("Ese correo ya está registrado.");

        var psi = new Psicologo { Nombre = req.Nombre.Trim(), Email = email, PasswordHash = hasher.Hash(req.Password) };
        db.Psicologos.Add(psi);
        await db.SaveChangesAsync(ct);
        return tokens.Crear(psi);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        const string credencialesInvalidas = "Correo o contraseña incorrectos.";
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var email = req.Email.Trim().ToLowerInvariant();
        var psi = await db.Psicologos.FirstOrDefaultAsync(p => p.Email == email, ct);

        if (psi is null)
        {
            auditoria.Registrar(null, "login_fallido");
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedAppException(credencialesInvalidas);
        }

        // El bloqueo se revisa antes que la contraseña: acertarla no lo salta.
        if (psi.BloqueadoHasta is { } hasta && hasta > ahora)
        {
            var minutos = (int)Math.Ceiling((hasta - ahora).TotalMinutes);
            throw new UnauthorizedAppException($"Cuenta bloqueada temporalmente por varios intentos fallidos. Intenta de nuevo en {minutos} min.");
        }

        if (!hasher.Verify(req.Password, psi.PasswordHash))
        {
            psi.IntentosFallidos++;
            auditoria.Registrar(psi.Id, "login_fallido");
            if (psi.IntentosFallidos >= MaxIntentosFallidos)
            {
                psi.BloqueadoHasta = ahora + DuracionBloqueo;
                psi.IntentosFallidos = 0;
                auditoria.Registrar(psi.Id, "cuenta_bloqueada", "Cuenta", psi.Id, $"{MaxIntentosFallidos} intentos fallidos");
            }
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedAppException(credencialesInvalidas);
        }

        if (!psi.Activo)
        {
            auditoria.Registrar(psi.Id, "login_fallido", "Cuenta", psi.Id, "cuenta desactivada");
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedAppException("La cuenta está desactivada. Contacta a la dirección.");
        }

        psi.IntentosFallidos = 0;
        psi.BloqueadoHasta = null;
        psi.UltimoLoginEn = ahora;
        auditoria.Registrar(psi.Id, "login_ok");
        await db.SaveChangesAsync(ct);
        return tokens.Crear(psi);
    }

    public async Task<PsicologoDto> ObtenerAsync(int psicologoId, CancellationToken ct = default)
    {
        var psi = await db.Psicologos.FindAsync([psicologoId], ct)
                  ?? throw new UnauthorizedAppException("Sesión no válida.");
        return PsicologoDto.De(psi);
    }

    public async Task<AuthResponse> CambiarPasswordAsync(int psicologoId, CambiarPasswordRequest req, CancellationToken ct = default)
    {
        var psi = await db.Psicologos.FindAsync([psicologoId], ct)
                  ?? throw new UnauthorizedAppException("Sesión no válida.");

        // 400 y no 401: un 401 con sesión abierta haría que el cliente cierre la sesión.
        if (!hasher.Verify(req.Actual, psi.PasswordHash))
            throw new BusinessRuleException("La contraseña actual no es correcta.");
        if (req.Nueva == req.Actual)
            throw new BusinessRuleException("La nueva contraseña debe ser distinta de la actual.");

        psi.PasswordHash = hasher.Hash(req.Nueva);
        psi.DebeCambiarPassword = false;
        auditoria.Registrar(psi.Id, "cambiar_password", "Cuenta", psi.Id);
        await db.SaveChangesAsync(ct);
        return tokens.Crear(psi);
    }
}
