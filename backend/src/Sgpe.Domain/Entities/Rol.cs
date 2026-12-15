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

public static class RolExtensions
{
    /// <summary>Nombres de los roles activos, p. ej. ["Psicologo", "Admin"].</summary>
    public static string[] Nombres(this Rol roles) =>
        Enum.GetValues<Rol>().Where(r => r != Rol.Ninguno && roles.HasFlag(r)).Select(r => r.ToString()).ToArray();
}
