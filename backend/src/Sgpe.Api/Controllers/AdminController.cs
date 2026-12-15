using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;

namespace Sgpe.Api.Controllers;

/// <summary>Vistas globales de solo lectura para la dirección; sin contenido clínico.</summary>
[Route("api/admin"), Authorize(Roles = Politicas.Admin)]
public class AdminController(IAdminService admin) : ApiControllerBase
{
    [HttpGet("resumen")]
    public Task<ResumenAdminDto> Resumen(CancellationToken ct) => admin.ResumenAsync(ct);

    [HttpGet("pacientes")]
    public Task<List<PacienteAdminDto>> Pacientes([FromQuery] string? q, [FromQuery] int? psicologoId, CancellationToken ct) =>
        admin.PacientesAsync(PsicologoId, q, psicologoId, ct);

    [HttpGet("auditoria")]
    public Task<PaginaAuditoriaDto> Auditoria(
        [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, [FromQuery] int? actorId, [FromQuery] string? accion,
        [FromQuery] long? antesDeId, [FromQuery] int? limite, CancellationToken ct) =>
        admin.AuditoriaAsync(PsicologoId, desde, hasta, actorId, accion, antesDeId, limite, ct);
}
