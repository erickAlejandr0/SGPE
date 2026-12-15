namespace Sgpe.Domain.Entities;

public class Paciente
{
    public int Id { get; set; }
    public int PsicologoId { get; set; }
    public Psicologo? Psicologo { get; set; }

    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";
    public string? Email { get; set; }
    public string? Telefono { get; set; }
    public DateOnly? FechaNacimiento { get; set; }
    public string? Motivo { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public List<Cita> Citas { get; set; } = [];
}
