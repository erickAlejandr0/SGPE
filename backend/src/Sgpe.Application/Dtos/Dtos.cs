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

public record PsicologoDto(int Id, string Nombre, string Email);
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
