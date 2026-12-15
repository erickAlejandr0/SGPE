namespace Sgpe.Domain.Entities;

public class Psicologo
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public List<Paciente> Pacientes { get; set; } = [];
    public List<Cita> Citas { get; set; } = [];
}
