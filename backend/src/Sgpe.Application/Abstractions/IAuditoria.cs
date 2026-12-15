namespace Sgpe.Application.Abstractions;

/// <summary>Datos de la petición en curso que la auditoría necesita (los aporta la capa Api).</summary>
public interface IContextoSolicitud
{
    string? Ip { get; }

    /// <summary>"psicologo", "admin", "anonimo" o "sistema".</summary>
    string Contexto { get; }
}

public interface IAuditoria
{
    /// <summary>
    /// Agrega un evento al contexto de datos; se guarda junto con el resto de cambios de quien lo llama,
    /// de modo que la acción y su registro son atómicos. Nunca incluyas contraseñas ni contenido clínico.
    /// </summary>
    void Registrar(int? actorId, string accion, string? entidadTipo = null, int? entidadId = null, string? detalle = null);
}
