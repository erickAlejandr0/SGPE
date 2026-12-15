namespace Sgpe.Domain.Entities;

public enum TipoEntrada
{
    NotaSesion,
    Evaluacion,
    PlanTratamiento,
    Consentimiento
}

public enum EstadoEntrada
{
    /// <summary>Se edita libremente sobre la misma versión.</summary>
    Borrador,
    /// <summary>Congelada: cualquier cambio crea una versión nueva con motivo.</summary>
    Firmada,
    /// <summary>Retirada del uso clínico; se conserva y ya no admite cambios.</summary>
    Anulada
}

/// <summary>Expediente clínico de un paciente (uno por paciente, se crea con la primera entrada).</summary>
public class Expediente
{
    public int Id { get; set; }
    public int PacienteId { get; set; }
    public Paciente? Paciente { get; set; }
    public int PsicologoId { get; set; }
    public Psicologo? Psicologo { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public List<EntradaClinica> Entradas { get; set; } = [];
}

/// <summary>Documento del expediente. Su contenido vive en <see cref="Versiones"/>, que solo se agregan.</summary>
public class EntradaClinica
{
    public int Id { get; set; }
    public int ExpedienteId { get; set; }
    public Expediente? Expediente { get; set; }
    public int PsicologoId { get; set; }

    public TipoEntrada Tipo { get; set; }
    public int? CitaId { get; set; }
    public Cita? Cita { get; set; }
    public EstadoEntrada Estado { get; set; } = EstadoEntrada.Borrador;

    /// <summary>Número de la versión vigente (1 al crearse).</summary>
    public int VersionActual { get; set; } = 1;

    /// <summary>Contador de cambios; el cliente lo devuelve al guardar para detectar ediciones simultáneas.</summary>
    public int Revision { get; set; } = 1;

    public DateTime CreadoEn { get; set; }
    public DateTime? FirmadaEn { get; set; }
    public DateTime? AnuladaEn { get; set; }
    public string? MotivoAnulacion { get; set; }

    public List<EntradaVersion> Versiones { get; set; } = [];
}

/// <summary>Una versión del contenido. Cifrada en reposo y encadenada por hash con la anterior.</summary>
public class EntradaVersion
{
    public int Id { get; set; }
    public int EntradaId { get; set; }
    public EntradaClinica? Entrada { get; set; }
    public int Numero { get; set; }

    /// <summary>Título y texto serializados y cifrados (AES-GCM).</summary>
    public string ContenidoCifrado { get; set; } = "";

    /// <summary>Por qué se creó esta versión (obligatorio al corregir una entrada firmada).</summary>
    public string? Motivo { get; set; }
    public int AutorId { get; set; }
    public DateTime Fecha { get; set; }

    /// <summary>HMAC-SHA256 de esta versión encadenado con <see cref="HashAnterior"/>.</summary>
    public string Hash { get; set; } = "";
    public string? HashAnterior { get; set; }
}

/// <summary>Registro de lecturas del expediente (las escrituras ya quedan en las versiones).</summary>
public class AccesoExpediente
{
    public long Id { get; set; }
    public int PsicologoId { get; set; }
    public int PacienteId { get; set; }
    public int? EntradaId { get; set; }
    public string Accion { get; set; } = "";
    public DateTime Fecha { get; set; }
}
