using Sgpe.Domain.Entities;

namespace Sgpe.Application.Dtos;

public record ResumenAdminDto(
    int PersonalActivo, int PsicologosActivos, int TotalPacientes,
    int CasosAbiertos, Dictionary<string, int> CasosAbiertosPorUrgencia, int CasosSinMovimiento,
    int DiasSinMovimiento, int EventosUltimas24h);

/// <summary>Vista administrativa de un paciente: identifica y ubica, sin ningún dato clínico (ni motivo de consulta).</summary>
public record PacienteAdminDto(
    int Id, string Nombre, string Apellido, bool Activo, int PsicologoId, string PsicologoNombre,
    DateTime CreadoEn, int CasosAbiertos);

public record PaginaAuditoriaDto(List<EventoDto> Items, long? Siguiente);
