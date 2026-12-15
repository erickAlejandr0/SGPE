using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Tests;

public class CasoServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly RelojMutable _reloj = new(new DateTime(2026, 6, 1, 15, 0, 0, DateTimeKind.Utc));
    private readonly CasoService _svc;
    private readonly Psicologo _ana, _luis, _directora;
    private readonly Paciente _pacienteAna;

    public CasoServiceTests()
    {
        _svc = new CasoService(_t.Db, _t.Auditoria, _reloj);
        _ana = _t.NuevoPsicologo("ana@test.com");
        _luis = _t.NuevoPsicologo("luis@test.com");
        _directora = _t.NuevoPsicologo("dir@test.com", Rol.Psicologo | Rol.Admin);
        _pacienteAna = _t.NuevoPaciente(_ana);
    }

    public void Dispose() => _t.Dispose();

    private Task<CasoDetalleDto> ElevarAsync(Psicologo quien, Paciente p, UrgenciaCaso urgencia = UrgenciaCaso.Media) =>
        _svc.ElevarAsync(quien.Id, new ElevarCasoRequest(p.Id, MotivoCaso.NecesitaDerivacion, urgencia, "Requiere reunión con dirección"));

    // ---------- Elevar ----------

    [Fact]
    public async Task Elevar_crea_el_caso_abierto_con_su_primer_evento_y_lo_audita_sin_el_asunto()
    {
        var r = await ElevarAsync(_ana, _pacienteAna, UrgenciaCaso.Alta);

        Assert.Equal("Abierto", r.Caso.Estado);
        Assert.Equal("Alta", r.Caso.Urgencia);
        Assert.False(r.Caso.Autogestionado);
        Assert.Equal(1, r.Caso.Revision);
        Assert.Equal("Ana Lopez", r.Caso.PacienteNombre);
        Assert.Equal(["Creado"], r.Eventos.Select(e => e.Tipo));
        var evento = await _t.Db.EventosAuditoria.SingleAsync(e => e.Accion == "elevar_caso");
        Assert.Equal("NecesitaDerivacion / Alta", evento.Detalle);
        Assert.DoesNotContain("reunión", evento.Detalle);
    }

    [Fact]
    public async Task No_se_puede_elevar_el_caso_de_un_paciente_ajeno()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => ElevarAsync(_luis, _pacienteAna));
    }

    [Fact]
    public async Task Si_quien_eleva_tambien_es_administrador_el_caso_queda_autogestionado()
    {
        var suyo = _t.NuevoPaciente(_directora, "Beto", "Ruiz");

        var r = await ElevarAsync(_directora, suyo);

        Assert.True(r.Caso.Autogestionado);
    }

    [Fact]
    public async Task Un_paciente_con_casos_no_se_puede_eliminar()
    {
        await ElevarAsync(_ana, _pacienteAna);
        var pacientes = new PacienteService(_t.Db, _t.Auditoria);

        await Assert.ThrowsAsync<ConflictException>(() => pacientes.EliminarAsync(_ana.Id, _pacienteAna.Id));
    }

    // ---------- Aislamiento del psicólogo ----------

    [Fact]
    public async Task Cada_psicologo_solo_ve_y_anota_sus_propios_casos()
    {
        var caso = await ElevarAsync(_ana, _pacienteAna);

        Assert.Single(await _svc.ListarMisCasosAsync(_ana.Id));
        Assert.Empty(await _svc.ListarMisCasosAsync(_luis.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.ObtenerMioAsync(_luis.Id, caso.Caso.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.AgregarNotaMiaAsync(_luis.Id, caso.Caso.Id, new CasoNotaRequest("hola")));
    }

    [Fact]
    public async Task El_psicologo_puede_agregar_notas_pero_no_mueven_la_revision()
    {
        var caso = await ElevarAsync(_ana, _pacienteAna);

        var r = await _svc.AgregarNotaMiaAsync(_ana.Id, caso.Caso.Id, new CasoNotaRequest("  Seguimos en contacto  "));

        Assert.Equal(["Creado", "Nota"], r.Eventos.Select(e => e.Tipo));
        Assert.Equal("Seguimos en contacto", r.Eventos[1].Texto);
        Assert.Equal(1, r.Caso.Revision);
    }

    // ---------- Administración ----------

    [Fact]
    public async Task La_primera_vez_que_la_direccion_abre_el_caso_queda_constancia_de_visto_una_sola_vez()
    {
        var caso = await ElevarAsync(_ana, _pacienteAna);

        var primera = await _svc.ObtenerAsync(_directora.Id, caso.Caso.Id);
        var segunda = await _svc.ObtenerAsync(_directora.Id, caso.Caso.Id);

        Assert.Equal(["Creado", "Visto"], primera.Eventos.Select(e => e.Tipo));
        Assert.Equal(["Creado", "Visto"], segunda.Eventos.Select(e => e.Tipo));
        Assert.Equal(_directora.Id, primera.Eventos[1].ActorId);
        Assert.Equal(2, await _t.Db.EventosAuditoria.CountAsync(e => e.Accion == "ver_caso"));
    }

    [Fact]
    public async Task Abrir_el_propio_caso_no_cuenta_como_visto()
    {
        var suyo = _t.NuevoPaciente(_directora, "Beto", "Ruiz");
        var caso = await ElevarAsync(_directora, suyo);

        var r = await _svc.ObtenerAsync(_directora.Id, caso.Caso.Id);

        Assert.Equal(["Creado"], r.Eventos.Select(e => e.Tipo));
    }

    [Fact]
    public async Task El_ciclo_completo_reunion_seguimiento_cierre_y_reapertura_deja_toda_la_trazabilidad()
    {
        var caso = (await ElevarAsync(_ana, _pacienteAna)).Caso;
        var fecha = new DateTime(2026, 6, 5, 14, 0, 0, DateTimeKind.Utc);

        var r = await _svc.ProgramarReunionAsync(_directora.Id, caso.Id, new CasoReunionRequest(fecha, 1, "En mi oficina"));
        Assert.Equal("ReunionProgramada", r.Caso.Estado);
        Assert.Equal(fecha, r.Caso.ReunionEn);
        Assert.Equal(2, r.Caso.Revision);

        r = await _svc.CambiarEstadoAsync(_directora.Id, caso.Id, new CasoEstadoRequest(EstadoCaso.EnSeguimiento, 2, null));
        Assert.Equal("EnSeguimiento", r.Caso.Estado);

        r = await _svc.CerrarAsync(_directora.Id, caso.Id, new CasoCerrarRequest(ResultadoCaso.Derivado, 3, "Se derivó a bienestar"));
        Assert.Equal("Cerrado", r.Caso.Estado);
        Assert.Equal("Derivado", r.Caso.Resultado);
        Assert.NotNull(r.Caso.CerradoEn);

        r = await _svc.CambiarEstadoAsync(_directora.Id, caso.Id, new CasoEstadoRequest(EstadoCaso.Abierto, 4, "Surgió algo nuevo"));
        Assert.Equal("Abierto", r.Caso.Estado);
        Assert.Null(r.Caso.Resultado);
        Assert.Null(r.Caso.CerradoEn);

        Assert.Equal(["Creado", "ReunionProgramada", "EstadoCambiado", "Cerrado", "Reabierto"], r.Eventos.Select(e => e.Tipo));
        Assert.Equal("Derivado: Se derivó a bienestar", r.Eventos[3].Texto);
    }

    [Fact]
    public async Task Un_caso_cerrado_no_admite_notas_ni_cambios_salvo_reabrirlo()
    {
        var caso = (await ElevarAsync(_ana, _pacienteAna)).Caso;
        await _svc.CerrarAsync(_directora.Id, caso.Id, new CasoCerrarRequest(ResultadoCaso.SinAccionAdicional, 1, null));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _svc.AgregarNotaMiaAsync(_ana.Id, caso.Id, new CasoNotaRequest("tarde")));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _svc.AgregarNotaAsync(_directora.Id, caso.Id, new CasoNotaRequest("tarde")));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _svc.CerrarAsync(_directora.Id, caso.Id, new CasoCerrarRequest(ResultadoCaso.Derivado, 2, null)));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _svc.ProgramarReunionAsync(_directora.Id, caso.Id, new CasoReunionRequest(DateTime.UtcNow, 2, null)));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _svc.CambiarEstadoAsync(_directora.Id, caso.Id, new CasoEstadoRequest(EstadoCaso.EnSeguimiento, 2, null)));
    }

    [Theory]
    [InlineData(EstadoCaso.Cerrado)]
    [InlineData(EstadoCaso.ReunionProgramada)]
    [InlineData(EstadoCaso.Abierto)]
    public async Task Cambiar_estado_solo_permite_seguimiento_o_reabrir_desde_cerrado(EstadoCaso destino)
    {
        var caso = (await ElevarAsync(_ana, _pacienteAna)).Caso;

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.CambiarEstadoAsync(_directora.Id, caso.Id, new CasoEstadoRequest(destino, 1, null)));
    }

    [Fact]
    public async Task Una_revision_vieja_provoca_conflicto_para_no_pisar_cambios_ajenos()
    {
        var caso = (await ElevarAsync(_ana, _pacienteAna)).Caso;
        await _svc.CambiarEstadoAsync(_directora.Id, caso.Id, new CasoEstadoRequest(EstadoCaso.EnSeguimiento, 1, null));

        await Assert.ThrowsAsync<ConflictException>(() =>
            _svc.CerrarAsync(_directora.Id, caso.Id, new CasoCerrarRequest(ResultadoCaso.Derivado, 1, null)));
        Assert.Equal(EstadoCaso.EnSeguimiento, (await _t.Db.Casos.AsNoTracking().SingleAsync()).Estado);
    }

    [Fact]
    public async Task Listar_filtra_y_ordena_primero_lo_abierto_y_urgente()
    {
        var p2 = _t.NuevoPaciente(_ana, "Carla", "Soto");
        var baja = (await ElevarAsync(_ana, _pacienteAna, UrgenciaCaso.Baja)).Caso;
        _reloj.Avanzar(TimeSpan.FromMinutes(1));
        var inmediata = (await ElevarAsync(_ana, p2, UrgenciaCaso.Inmediata)).Caso;
        _reloj.Avanzar(TimeSpan.FromMinutes(1));
        var cerrada = (await ElevarAsync(_luis, _t.NuevoPaciente(_luis, "D", "E"), UrgenciaCaso.Inmediata)).Caso;
        await _svc.CerrarAsync(_directora.Id, cerrada.Id, new CasoCerrarRequest(ResultadoCaso.SinAccionAdicional, 1, null));

        var todos = await _svc.ListarAsync(_directora.Id, null, null, null);
        Assert.Equal([inmediata.Id, baja.Id, cerrada.Id], todos.Select(c => c.Id));

        Assert.Single(await _svc.ListarAsync(_directora.Id, EstadoCaso.Cerrado, null, null));
        Assert.Equal(2, (await _svc.ListarAsync(_directora.Id, null, null, _ana.Id)).Count);
        Assert.Single(await _svc.ListarAsync(_directora.Id, null, UrgenciaCaso.Baja, null));
    }

    [Fact]
    public async Task La_auditoria_de_casos_no_guarda_asunto_ni_notas()
    {
        var caso = (await ElevarAsync(_ana, _pacienteAna)).Caso;
        await _svc.AgregarNotaMiaAsync(_ana.Id, caso.Id, new CasoNotaRequest("texto sensible de la nota"));
        await _svc.CerrarAsync(_directora.Id, caso.Id, new CasoCerrarRequest(ResultadoCaso.Derivado, 1, "texto sensible del cierre"));

        var eventos = await _t.Db.EventosAuditoria.ToListAsync();

        Assert.All(eventos, e =>
        {
            Assert.DoesNotContain("sensible", e.Detalle ?? "");
            Assert.DoesNotContain("reunión con dirección", e.Detalle ?? "");
        });
        Assert.Contains(eventos, e => e.Accion == "cerrar_caso" && e.Detalle == "Derivado");
    }
}
