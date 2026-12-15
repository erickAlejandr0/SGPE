namespace Sgpe.Domain.Entities;

public enum MotivoCaso
{
    RiesgoPersonal,
    RiesgoATerceros,
    SolicitudEntidadExterna,
    NecesitaDerivacion,
    ConvivenciaInstitucional,
    Otro
}

public enum UrgenciaCaso { Baja, Media, Alta, Inmediata }

public enum EstadoCaso { Abierto, ReunionProgramada, EnSeguimiento, Cerrado }

public enum ResultadoCaso { SinAccionAdicional, Derivado, SeguimientoInterno, EscaladoExterno }

public enum TipoEventoCaso { Creado, Visto, ReunionProgramada, EstadoCambiado, Nota, Cerrado, Reabierto }

/// <summary>
/// Caso que el psicólogo eleva a la dirección. Solo guarda datos administrativos: el contenido de la
/// consulta se trata en persona y nunca viaja por el sistema.
/// </summary>
public class CasoElevado
{
    public int Id { get; set; }
    public int PacienteId { get; set; }
    public Paciente? Paciente { get; set; }

    /// <summary>Psicólogo tratante que eleva el caso.</summary>
    public int PsicologoId { get; set; }
    public Psicologo? Psicologo { get; set; }

    public MotivoCaso Motivo { get; set; }
    public UrgenciaCaso Urgencia { get; set; }

    /// <summary>Resumen administrativo (sin datos clínicos).</summary>
    public string Asunto { get; set; } = "";
    public EstadoCaso Estado { get; set; } = EstadoCaso.Abierto;

    /// <summary>La cuenta que lo elevó también es administradora: no hay un tercero que lo revise.</summary>
    public bool Autogestionado { get; set; }

    public DateTime? ReunionEn { get; set; }
    public ResultadoCaso? Resultado { get; set; }

    /// <summary>Contador de cambios de estado; el cliente lo devuelve para detectar ediciones simultáneas.</summary>
    public int Revision { get; set; } = 1;

    public DateTime CreadoEn { get; set; }
    public DateTime? CerradoEn { get; set; }

    public List<CasoEvento> Eventos { get; set; } = [];
}

/// <summary>Línea de tiempo del caso; solo se agrega.</summary>
public class CasoEvento
{
    public int Id { get; set; }
    public int CasoId { get; set; }
    public CasoElevado? Caso { get; set; }
    public DateTime Fecha { get; set; }
    public int ActorId { get; set; }
    public TipoEventoCaso Tipo { get; set; }
    public string? Texto { get; set; }
}
