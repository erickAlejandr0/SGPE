using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;

namespace Sgpe.Api.Controllers;

[Route("api/citas"), Authorize(Roles = Politicas.Psicologo)]
public class CitasController(ICitaService citas) : ApiControllerBase
{
    [HttpGet]
    public Task<List<CitaDto>> Listar([FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, [FromQuery] int? pacienteId, CancellationToken ct) =>
        citas.ListarAsync(PsicologoId, desde, hasta, pacienteId, ct);

    [HttpGet("{id:int}")]
    public Task<CitaDto> Obtener(int id, CancellationToken ct) => citas.ObtenerAsync(PsicologoId, id, ct);

    [HttpPost]
    public async Task<ActionResult<CitaDto>> Crear(CitaRequest req, CancellationToken ct)
    {
        var c = await citas.CrearAsync(PsicologoId, req, ct);
        return CreatedAtAction(nameof(Obtener), new { id = c.Id }, c);
    }

    [HttpPut("{id:int}")]
    public Task<CitaDto> Actualizar(int id, CitaRequest req, CancellationToken ct) =>
        citas.ActualizarAsync(PsicologoId, id, req, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        await citas.EliminarAsync(PsicologoId, id, ct);
        return NoContent();
    }
}
