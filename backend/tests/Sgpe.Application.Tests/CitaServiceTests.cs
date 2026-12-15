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

    // ---- Choques de horario ----
    private static readonly DateTime Base = new(2026, 5, 10, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Crear_con_horario_traslapado_lanza_conflicto()
    {
        var psi = _t.NuevoPsicologo();
        var pac = _t.NuevoPaciente(psi);
        await _svc.CrearAsync(psi.Id, Req(pac.Id, Base)); // 10:00-10:50

        await Assert.ThrowsAsync<ConflictException>(() => _svc.CrearAsync(psi.Id, Req(pac.Id, Base.AddMinutes(30))));
        await Assert.ThrowsAsync<ConflictException>(() => _svc.CrearAsync(psi.Id, Req(pac.Id, Base.AddMinutes(-40))));
        await Assert.ThrowsAsync<ConflictException>(() => _svc.CrearAsync(psi.Id, Req(pac.Id, Base)));
        Assert.Single(_t.Db.Citas);
    }

    [Fact]
    public async Task Citas_consecutivas_sin_traslape_se_permiten()
    {
        var psi = _t.NuevoPsicologo();
        var pac = _t.NuevoPaciente(psi);
        await _svc.CrearAsync(psi.Id, Req(pac.Id, Base));                       // 10:00-10:50

        await _svc.CrearAsync(psi.Id, Req(pac.Id, Base.AddMinutes(50)));        // 10:50-11:40
        await _svc.CrearAsync(psi.Id, Req(pac.Id, Base.AddMinutes(-50)));       // 09:10-10:00

        Assert.Equal(3, _t.Db.Citas.Count());
    }

    [Fact]
    public async Task Una_cita_cancelada_no_bloquea_el_horario()
    {
        var psi = _t.NuevoPsicologo();
        var pac = _t.NuevoPaciente(psi);
        await _svc.CrearAsync(psi.Id, new CitaRequest(pac.Id, Base, 50, EstadoCita.Cancelada, null));

        await _svc.CrearAsync(psi.Id, Req(pac.Id, Base));

        Assert.Equal(2, _t.Db.Citas.Count());
    }

    [Fact]
    public async Task Otro_psicologo_puede_usar_el_mismo_horario()
    {
        var a = _t.NuevoPsicologo("a@test.com");
        var b = _t.NuevoPsicologo("b@test.com");
        await _svc.CrearAsync(a.Id, Req(_t.NuevoPaciente(a).Id, Base));

        await _svc.CrearAsync(b.Id, Req(_t.NuevoPaciente(b).Id, Base));

        Assert.Equal(2, _t.Db.Citas.Count());
    }

    [Fact]
    public async Task Actualizar_una_cita_no_choca_consigo_misma_pero_si_con_otras()
    {
        var psi = _t.NuevoPsicologo();
        var pac = _t.NuevoPaciente(psi);
        var c1 = await _svc.CrearAsync(psi.Id, Req(pac.Id, Base));
        await _svc.CrearAsync(psi.Id, Req(pac.Id, Base.AddHours(2)));

        await _svc.ActualizarAsync(psi.Id, c1.Id, Req(pac.Id, Base.AddMinutes(10)));          // se mueve sobre sí misma
        await Assert.ThrowsAsync<ConflictException>(() =>
            _svc.ActualizarAsync(psi.Id, c1.Id, Req(pac.Id, Base.AddHours(2).AddMinutes(20)))); // choca con la otra
    }
}
