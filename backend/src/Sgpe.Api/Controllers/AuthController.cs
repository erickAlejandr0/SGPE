using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;

namespace Sgpe.Api.Controllers;

[Route("api/auth")]
public class AuthController(IAuthService auth) : ApiControllerBase
{
    [HttpPost("register"), AllowAnonymous, EnableRateLimiting("auth")]
    public Task<AuthResponse> Register(RegisterRequest req, CancellationToken ct) => auth.RegistrarAsync(req, ct);

    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("auth")]
    public Task<AuthResponse> Login(LoginRequest req, CancellationToken ct) => auth.LoginAsync(req, ct);

    [HttpPost("cambiar-password"), Authorize, EnableRateLimiting("auth")]
    public Task<AuthResponse> CambiarPassword(CambiarPasswordRequest req, CancellationToken ct) =>
        auth.CambiarPasswordAsync(PsicologoId, req, ct);

    [HttpGet("me"), Authorize]
    public Task<PsicologoDto> Me(CancellationToken ct) => auth.ObtenerAsync(PsicologoId, ct);
}
