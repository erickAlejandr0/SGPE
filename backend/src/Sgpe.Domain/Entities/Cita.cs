namespace Sgpe.Domain.Entities;

public enum EstadoCita
{
    Programada,
    Completada,
    Cancelada
}

public class Cita
{
    public int Id { get; set; }
    public int PsicologoId { get; set; }
    public Psicologo? Psicologo { get; set; }
    public int PacienteId { get; set; }
    public Paciente? Paciente { get; set; }

    /// <summary>Fecha y hora de inicio, siempre en UTC.</summary>
    public DateTime Inicio { get; set; }
    public int DuracionMin { get; set; } = 50;
    public EstadoCita Estado { get; set; } = EstadoCita.Programada;
    public string? Notas { get; set; }
}
