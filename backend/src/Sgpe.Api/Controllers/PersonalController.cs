using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;

namespace Sgpe.Api.Controllers;

/// <summary>Panel de personal: crear cuentas, entregar credenciales y gestionar roles. Solo administración.</summary>
[Route("api/admin/personal"), Authorize(Roles = Politicas.Admin)]
public class PersonalController(IPersonalService personal) : ApiControllerBase
{
    [HttpGet]
    public Task<List<PersonalDto>> Listar(CancellationToken ct) => personal.ListarAsync(PsicologoId, ct);

    [HttpPost]
    public Task<CredencialDto> Crear(PersonalRequest req, CancellationToken ct) => personal.CrearAsync(PsicologoId, req, ct);

    [HttpPut("{id:int}")]
    public Task<PersonalDto> Actualizar(int id, PersonalActualizarRequest req, CancellationToken ct) =>
        personal.ActualizarAsync(PsicologoId, id, req, ct);

    [HttpPut("{id:int}/roles")]
    public Task<PersonalDto> CambiarRoles(int id, RolesRequest req, CancellationToken ct) =>
        personal.CambiarRolesAsync(PsicologoId, id, req, ct);

    [HttpPatch("{id:int}/activo")]
    public Task<PersonalDto> CambiarActivo(int id, ActivoRequest req, CancellationToken ct) =>
        personal.CambiarActivoAsync(PsicologoId, id, req, ct);

    [HttpPost("{id:int}/restablecer-password")]
    public Task<CredencialDto> RestablecerPassword(int id, CancellationToken ct) =>
        personal.RestablecerPasswordAsync(PsicologoId, id, ct);

    [HttpGet("{id:int}/historial")]
    public Task<List<EventoDto>> Historial(int id, CancellationToken ct) => personal.HistorialAsync(PsicologoId, id, ct);
}
