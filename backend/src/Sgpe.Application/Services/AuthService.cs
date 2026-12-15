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
}

public class AuthService(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens) : IAuthService
{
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
        var email = req.Email.Trim().ToLowerInvariant();
        var psi = await db.Psicologos.FirstOrDefaultAsync(p => p.Email == email, ct);

        if (psi is null || !hasher.Verify(req.Password, psi.PasswordHash))
            throw new UnauthorizedAppException("Correo o contraseña incorrectos.");

        return tokens.Crear(psi);
    }

    public async Task<PsicologoDto> ObtenerAsync(int psicologoId, CancellationToken ct = default)
    {
        var psi = await db.Psicologos.FindAsync([psicologoId], ct)
                  ?? throw new UnauthorizedAppException("Sesión no válida.");
        return new PsicologoDto(psi.Id, psi.Nombre, psi.Email);
    }
}
