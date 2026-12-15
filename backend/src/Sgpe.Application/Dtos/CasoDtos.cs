using System.ComponentModel.DataAnnotations;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Dtos;

// Los casos elevados guardan solo datos administrativos: nunca contenido clínico.

public record ElevarCasoRequest(
    int PacienteId,
    MotivoCaso Motivo,
    UrgenciaCaso Urgencia,
    [Required, StringLength(200, MinimumLength = 3)] string Asunto);

public record CasoNotaRequest([Required, StringLength(1000, MinimumLength = 1)] string Texto);

public record CasoReunionRequest(DateTime Fecha, int Revision, [StringLength(500)] string? Texto);
public record CasoEstadoRequest(EstadoCaso Estado, int Revision, [StringLength(500)] string? Texto);
public record CasoCerrarRequest(ResultadoCaso Resultado, int Revision, [StringLength(500)] string? Texto);

public record CasoDto(
    int Id, int PacienteId, string PacienteNombre, int PsicologoId, string PsicologoNombre,
    string Motivo, string Urgencia, string Asunto, string Estado, bool Autogestionado,
    DateTime? ReunionEn, string? Resultado, int Revision, DateTime CreadoEn, DateTime? CerradoEn,
    DateTime UltimoMovimiento);

public record CasoEventoDto(int Id, DateTime Fecha, int ActorId, string ActorNombre, string Tipo, string? Texto);

public record CasoDetalleDto(CasoDto Caso, List<CasoEventoDto> Eventos);
