using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;

namespace Sgpe.Api.Controllers;

[Route("api/resumen"), Authorize]
public class ResumenController(IResumenService resumen) : ApiControllerBase
{
    [HttpGet]
    public Task<ResumenDto> Obtener([FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, CancellationToken ct) =>
        resumen.ObtenerAsync(PsicologoId, desde, hasta, ct);
}
