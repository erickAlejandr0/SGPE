namespace Sgpe.Domain.Entities;

/// <summary>
/// Registro de auditoría del sistema. Solo se agrega: no hay edición ni borrado.
/// Nunca guarda contraseñas ni contenido clínico.
/// </summary>
public class EventoAuditoria
{
    public long Id { get; set; }
    public DateTime Fecha { get; set; }

    /// <summary>Cuenta que actuó (null si fue un intento anónimo, p. ej. un login con un correo inexistente).</summary>
    public int? ActorId { get; set; }

    /// <summary>Desde dónde actuó: "psicologo", "admin", "anonimo" o "sistema". Una misma cuenta puede tener ambos roles.</summary>
    public string Contexto { get; set; } = "";

    public string Accion { get; set; } = "";
    public string? EntidadTipo { get; set; }
    public int? EntidadId { get; set; }
    public string? Detalle { get; set; }
    public string? Ip { get; set; }
}
