namespace Sgpe.Domain.Entities;

public class Psicologo
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public Rol Roles { get; set; } = Rol.Psicologo;

    /// <summary>Una cuenta desactivada no puede entrar, pero conserva sus datos.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Se activa con una contraseña temporal: hay que cambiarla antes de hacer nada más.</summary>
    public bool DebeCambiarPassword { get; set; }

    public DateTime? UltimoLoginEn { get; set; }
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHasta { get; set; }

    /// <summary>Quién creó la cuenta (null si vino de la siembra).</summary>
    public int? CreadoPor { get; set; }

    public List<Paciente> Pacientes { get; set; } = [];
    public List<Cita> Citas { get; set; } = [];
}
