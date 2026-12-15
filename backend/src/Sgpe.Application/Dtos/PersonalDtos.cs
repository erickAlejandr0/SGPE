using System.ComponentModel.DataAnnotations;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Dtos;

// ---- Panel de personal (solo administración) ----
public record PersonalDto(
    int Id, string Nombre, string Email, string[] Roles, bool Activo, bool DebeCambiarPassword,
    DateTime? UltimoLoginEn, DateTime CreadoEn, int Pacientes);

public record PersonalRequest(
    [Required, StringLength(120, MinimumLength = 2)] string Nombre,
    [Required, EmailAddress, StringLength(200)] string Email,
    [Required] Rol[] Roles);

public record PersonalActualizarRequest(
    [Required, StringLength(120, MinimumLength = 2)] string Nombre,
    [Required, EmailAddress, StringLength(200)] string Email);

public record RolesRequest([Required] Rol[] Roles);
public record ActivoRequest(bool Activo);

/// <summary>La contraseña temporal solo se devuelve aquí, una vez: en la base solo queda su hash.</summary>
public record CredencialDto(PersonalDto Cuenta, string PasswordTemporal);
