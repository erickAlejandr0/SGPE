using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Tests;

public class CitaServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly CitaService _svc;

    public CitaServiceTests() => _svc = new CitaService(_t.Db);
    public void Dispose() => _t.Dispose();

    private static CitaRequest Req(int pacienteId, DateTime inicio) =>
        new(pacienteId, inicio, 50, EstadoCita.Programada, null);

    [Fact]
    public async Task Crear_devuelve_nombre_del_paciente_y_fecha_en_utc()
    {
        var psi = _t.NuevoPsicologo();
        var pac = _t.NuevoPaciente(psi, "Ana", "Lopez");

        var dto = await _svc.CrearAsync(psi.Id, Req(pac.Id, new DateTime(2026, 5, 1, 15, 0, 0, DateTimeKind.Utc)));

        Assert.Equal("Ana Lopez", dto.PacienteNombre);
        Assert.Equal(DateTimeKind.Utc, dto.Inicio.Kind);
        Assert.Equal(15, dto.Inicio.Hour);
    }

    [Fact]
    public async Task Crear_con_paciente_de_otro_psicologo_lanza_regla_de_negocio()
    {
        var a = _t.NuevoPsicologo("a@test.com");
        var b = _t.NuevoPsicologo("b@test.com");
        var pacienteDeA = _t.NuevoPaciente(a);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _svc.CrearAsync(b.Id, Req(pacienteDeA.Id, DateTime.UtcNow)));
        Assert.Empty(_t.Db.Citas);
    }

    [Fact]
    public async Task Listar_filtra_por_rango_de_fechas_y_ordena_por_inicio()
    {
        var psi = _t.NuevoPsicologo();
        var pac = _t.NuevoPaciente(psi);
        var d = new DateTime(2026, 5, 10, 0, 0, 0, DateTimeKind.Utc);
        await _svc.CrearAsync(psi.Id, Req(pac.Id, d.AddDays(2)));
        await _svc.CrearAsync(psi.Id, Req(pac.Id, d.AddHours(10)));
        await _svc.CrearAsync(psi.Id, Req(pac.Id, d.AddDays(30)));

        var lista = await _svc.ListarAsync(psi.Id, d, d.AddDays(5), null);

        Assert.Equal(2, lista.Count);
        Assert.True(lista[0].Inicio < lista[1].Inicio);
    }

    [Fact]
    public async Task Actualizar_y_eliminar_cita_ajena_lanzan_no_encontrado()
    {
        var a = _t.NuevoPsicologo("a@test.com");
        var b = _t.NuevoPsicologo("b@test.com");
        var pacB = _t.NuevoPaciente(b);
        var cita = await _svc.CrearAsync(a.Id, Req(_t.NuevoPaciente(a).Id, DateTime.UtcNow));

        await Assert.ThrowsAsync<NotFoundException>(() => _svc.ActualizarAsync(b.Id, cita.Id, Req(pacB.Id, DateTime.UtcNow)));
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.EliminarAsync(b.Id, cita.Id));
    }
}
