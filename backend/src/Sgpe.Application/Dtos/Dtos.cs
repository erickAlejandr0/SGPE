using System.ComponentModel.DataAnnotations;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Dtos;

// ---- Auth ----
public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record RegisterRequest(
    [Required, StringLength(120, MinimumLength = 2)] string Nombre,
    [Required, EmailAddress, StringLength(200)] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password);

public record PsicologoDto(int Id, string Nombre, string Email, string[] Roles, bool DebeCambiarPassword)
{
    public static PsicologoDto De(Psicologo p) => new(p.Id, p.Nombre, p.Email, p.Roles.Nombres(), p.DebeCambiarPassword);
}

public record CambiarPasswordRequest(
    [Required] string Actual,
    [Required, StringLength(100, MinimumLength = 10)] string Nueva);
public record AuthResponse(string Token, DateTime ExpiraEn, PsicologoDto Psicologo);

// ---- Pacientes ----
public record PacienteRequest(
    [Required, StringLength(100)] string Nombre,
    [Required, StringLength(100)] string Apellido,
    [EmailAddress, StringLength(200)] string? Email,
    [StringLength(30)] string? Telefono,
    DateOnly? FechaNacimiento,
    [StringLength(1000)] string? Motivo,
    bool Activo = true);

public record PacienteDto(
    int Id, string Nombre, string Apellido, string? Email, string? Telefono,
    DateOnly? FechaNacimiento, string? Motivo, bool Activo);

// ---- Citas ----
public record CitaRequest(
    [Range(1, int.MaxValue)] int PacienteId,
    DateTime Inicio,
    [Range(10, 480)] int DuracionMin,
    EstadoCita Estado,
    [StringLength(2000)] string? Notas);

public record CitaDto(
    int Id, int PacienteId, string PacienteNombre, DateTime Inicio,
    int DuracionMin, string Estado, string? Notas);

// ---- Resumen ----
public record ResumenDto(int PacientesActivos, int CitasHoy, int CitasPendientes, List<CitaDto> Proximas);

// ---- Expediente clínico ----
public record EntradaRequest(
    TipoEntrada Tipo,
    int? CitaId,
    [Required, StringLength(200)] string Titulo,
    [Required, StringLength(20000)] string Texto);

/// <param name="RevisionBase">Revisión que el cliente tenía al abrir la entrada; si cambió, responde 409.</param>
/// <param name="Motivo">Obligatorio al corregir una entrada ya firmada.</param>
public record EntradaActualizarRequest(
    [Required, StringLength(200)] string Titulo,
    [Required, StringLength(20000)] string Texto,
    int RevisionBase,
    [StringLength(500)] string? Motivo);

public record FirmarRequest(int RevisionBase);
public record AnularRequest([Required, StringLength(500)] string Motivo, int RevisionBase);
public record RestaurarRequest(int RevisionBase, [StringLength(500)] string? Motivo);

public record EntradaDto(
    int Id, int PacienteId, string Tipo, int? CitaId, string Estado,
    int VersionActual, int Revision, string Titulo, string Texto,
    DateTime CreadoEn, DateTime ActualizadaEn, DateTime? FirmadaEn, DateTime? AnuladaEn,
    string? MotivoAnulacion, string? UltimoMotivo);

public record ExpedienteDto(int PacienteId, List<EntradaDto> Entradas);

public record VersionDto(int Numero, string Titulo, string Texto, string? Motivo, int AutorId, DateTime Fecha, string Hash);

public record VerificacionDto(bool Integra, int VersionesRevisadas, int? VersionInvalida, string Mensaje);
