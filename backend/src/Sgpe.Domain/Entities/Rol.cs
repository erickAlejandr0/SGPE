namespace Sgpe.Domain.Entities;

/// <summary>Roles de una cuenta. Se combinan: la directora es <c>Psicologo | Admin</c>.</summary>
[Flags]
public enum Rol
{
    Ninguno = 0,
    /// <summary>Atiende pacientes propios: agenda, expedientes y casos que eleva.</summary>
    Psicologo = 1,
    /// <summary>Administra personal y ve (sin contenido clínico) pacientes, casos y auditoría de todo el sistema.</summary>
    Admin = 2
}
