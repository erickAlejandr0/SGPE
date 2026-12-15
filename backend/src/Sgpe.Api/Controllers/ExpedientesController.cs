using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;

namespace Sgpe.Api.Controllers;

/// <summary>Expediente clínico. No hay DELETE: las entradas se anulan, nunca se borran.</summary>
[Route("api"), Authorize(Roles = Politicas.Psicologo)]
public class ExpedientesController(IExpedienteService expedientes) : ApiControllerBase
{
    [HttpGet("pacientes/{pacienteId:int}/expediente")]
    public Task<ExpedienteDto> Obtener(int pacienteId, CancellationToken ct) =>
        expedientes.ObtenerExpedienteAsync(PsicologoId, pacienteId, ct);

    [HttpPost("pacientes/{pacienteId:int}/expediente/entradas")]
    public async Task<ActionResult<EntradaDto>> Crear(int pacienteId, EntradaRequest req, CancellationToken ct)
    {
        var e = await expedientes.CrearEntradaAsync(PsicologoId, pacienteId, req, ct);
        return CreatedAtAction(nameof(ObtenerEntrada), new { id = e.Id }, e);
    }

    [HttpGet("entradas/{id:int}")]
    public Task<EntradaDto> ObtenerEntrada(int id, CancellationToken ct) =>
        expedientes.ObtenerEntradaAsync(PsicologoId, id, ct);

    [HttpPut("entradas/{id:int}")]
    public Task<EntradaDto> Actualizar(int id, EntradaActualizarRequest req, CancellationToken ct) =>
        expedientes.ActualizarAsync(PsicologoId, id, req, ct);

    [HttpPost("entradas/{id:int}/firmar")]
    public Task<EntradaDto> Firmar(int id, FirmarRequest req, CancellationToken ct) =>
        expedientes.FirmarAsync(PsicologoId, id, req, ct);

    [HttpPost("entradas/{id:int}/anular")]
    public Task<EntradaDto> Anular(int id, AnularRequest req, CancellationToken ct) =>
        expedientes.AnularAsync(PsicologoId, id, req, ct);

    [HttpGet("entradas/{id:int}/versiones")]
    public Task<List<VersionDto>> Versiones(int id, CancellationToken ct) =>
        expedientes.ListarVersionesAsync(PsicologoId, id, ct);

    [HttpGet("entradas/{id:int}/versiones/{numero:int}")]
    public Task<VersionDto> Version(int id, int numero, CancellationToken ct) =>
        expedientes.ObtenerVersionAsync(PsicologoId, id, numero, ct);

    [HttpPost("entradas/{id:int}/versiones/{numero:int}/restaurar")]
    public Task<EntradaDto> Restaurar(int id, int numero, RestaurarRequest req, CancellationToken ct) =>
        expedientes.RestaurarAsync(PsicologoId, id, numero, req, ct);

    [HttpGet("entradas/{id:int}/verificar")]
    public Task<VerificacionDto> Verificar(int id, CancellationToken ct) =>
        expedientes.VerificarAsync(PsicologoId, id, ct);
}
