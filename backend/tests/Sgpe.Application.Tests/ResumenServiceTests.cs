using Sgpe.Application.Services;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Tests;

public class ResumenServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    public void Dispose() => _t.Dispose();

    [Fact]
    public async Task Cuenta_pacientes_activos_citas_de_hoy_y_pendientes()
    {
        var ahora = new DateTime(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);
        var psi = _t.NuevoPsicologo();
        var activo = _t.NuevoPaciente(psi);
        _t.NuevoPaciente(psi, "Inactivo", "X", activo: false);

        void Cita(DateTime inicio, EstadoCita estado) =>
            _t.Db.Citas.Add(new Cita { PsicologoId = psi.Id, PacienteId = activo.Id, Inicio = inicio, Estado = estado });

        Cita(ahora.AddHours(3), EstadoCita.Programada);    // hoy, pendiente
        Cita(ahora.AddHours(4), EstadoCita.Cancelada);     // hoy, cancelada: no cuenta
        Cita(ahora.AddDays(1), EstadoCita.Programada);     // mañana, pendiente
        Cita(ahora.AddDays(-2), EstadoCita.Completada);    // pasada
        _t.Db.SaveChanges();

        var svc = new ResumenService(_t.Db, new RelojFijo(ahora));
        var r = await svc.ObtenerAsync(psi.Id, ahora.Date, ahora.Date.AddDays(1));

        Assert.Equal(1, r.PacientesActivos);
        Assert.Equal(1, r.CitasHoy);
        Assert.Equal(2, r.CitasPendientes);
        Assert.Equal(2, r.Proximas.Count);
    }
}
