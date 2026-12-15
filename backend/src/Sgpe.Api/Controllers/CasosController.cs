using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;
using Sgpe.Domain.Entities;

namespace Sgpe.Api.Controllers;

/// <summary>El psicólogo eleva casos de sus propios pacientes a la dirección y sigue su trazabilidad.</summary>
[Route("api/casos"), Authorize(Roles = Politicas.Psicologo)]
public class CasosController(ICasoService casos) : ApiControllerBase
{
    [HttpPost]
    public Task<CasoDetalleDto> Elevar(ElevarCasoRequest req, CancellationToken ct) => casos.ElevarAsync(PsicologoId, req, ct);

    [HttpGet]
    public Task<List<CasoDto>> Listar(CancellationToken ct) => casos.ListarMisCasosAsync(PsicologoId, ct);

    [HttpGet("{id:int}")]
    public Task<CasoDetalleDto> Obtener(int id, CancellationToken ct) => casos.ObtenerMioAsync(PsicologoId, id, ct);

    [HttpPost("{id:int}/notas")]
    public Task<CasoDetalleDto> Nota(int id, CasoNotaRequest req, CancellationToken ct) => casos.AgregarNotaMiaAsync(PsicologoId, id, req, ct);
}

/// <summary>La dirección ve todos los casos elevados y decide qué hacer con ellos.</summary>
[Route("api/admin/casos"), Authorize(Roles = Politicas.Admin)]
public class AdminCasosController(ICasoService casos) : ApiControllerBase
{
    [HttpGet]
    public Task<List<CasoDto>> Listar([FromQuery] EstadoCaso? estado, [FromQuery] UrgenciaCaso? urgencia, [FromQuery] int? psicologoId, CancellationToken ct) =>
        casos.ListarAsync(PsicologoId, estado, urgencia, psicologoId, ct);

    [HttpGet("{id:int}")]
    public Task<CasoDetalleDto> Obtener(int id, CancellationToken ct) => casos.ObtenerAsync(PsicologoId, id, ct);

    [HttpPost("{id:int}/reunion")]
    public Task<CasoDetalleDto> Reunion(int id, CasoReunionRequest req, CancellationToken ct) => casos.ProgramarReunionAsync(PsicologoId, id, req, ct);

    [HttpPost("{id:int}/estado")]
    public Task<CasoDetalleDto> Estado(int id, CasoEstadoRequest req, CancellationToken ct) => casos.CambiarEstadoAsync(PsicologoId, id, req, ct);

    [HttpPost("{id:int}/cerrar")]
    public Task<CasoDetalleDto> Cerrar(int id, CasoCerrarRequest req, CancellationToken ct) => casos.CerrarAsync(PsicologoId, id, req, ct);

    [HttpPost("{id:int}/notas")]
    public Task<CasoDetalleDto> Nota(int id, CasoNotaRequest req, CancellationToken ct) => casos.AgregarNotaAsync(PsicologoId, id, req, ct);
}
