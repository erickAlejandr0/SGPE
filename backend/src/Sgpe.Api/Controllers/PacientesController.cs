using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;

namespace Sgpe.Api.Controllers;

[Route("api/pacientes"), Authorize(Roles = Politicas.Psicologo)]
public class PacientesController(IPacienteService pacientes) : ApiControllerBase
{
    [HttpGet]
    public Task<List<PacienteDto>> Listar([FromQuery] string? q, [FromQuery] bool soloActivos, CancellationToken ct) =>
        pacientes.ListarAsync(PsicologoId, q, soloActivos, ct);

    [HttpGet("{id:int}")]
    public Task<PacienteDto> Obtener(int id, CancellationToken ct) => pacientes.ObtenerAsync(PsicologoId, id, ct);

    [HttpPost]
    public async Task<ActionResult<PacienteDto>> Crear(PacienteRequest req, CancellationToken ct)
    {
        var p = await pacientes.CrearAsync(PsicologoId, req, ct);
        return CreatedAtAction(nameof(Obtener), new { id = p.Id }, p);
    }

    [HttpPut("{id:int}")]
    public Task<PacienteDto> Actualizar(int id, PacienteRequest req, CancellationToken ct) =>
        pacientes.ActualizarAsync(PsicologoId, id, req, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        await pacientes.EliminarAsync(PsicologoId, id, ct);
        return NoContent();
    }
}
