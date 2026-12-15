using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Tests;

public class AdminServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly RelojMutable _reloj = new(new DateTime(2026, 6, 10, 12, 0, 0, DateTimeKind.Utc));
    private readonly AuditoriaService _aud;
    private readonly AdminService _svc;
    private readonly CasoService _casos;
    private readonly Psicologo _ana, _luis, _directora;

    public AdminServiceTests()
    {
        _aud = new AuditoriaService(_t.Db, _t.Contexto, _reloj); // misma hora que el resto, para poder avanzar el reloj
        _svc = new AdminService(_t.Db, _aud, _reloj);
        _casos = new CasoService(_t.Db, _aud, _reloj);
        _ana = _t.NuevoPsicologo("ana@test.com");
        _luis = _t.NuevoPsicologo("luis@test.com");
        _directora = _t.NuevoPsicologo("dir@test.com", Rol.Psicologo | Rol.Admin);
    }

    public void Dispose() => _t.Dispose();

    private Task<CasoDetalleDto> ElevarAsync(Psicologo quien, Paciente p, UrgenciaCaso u) =>
        _casos.ElevarAsync(quien.Id, new ElevarCasoRequest(p.Id, MotivoCaso.Otro, u, "Asunto administrativo"));

    // ---------- Resumen ----------

    [Fact]
    public async Task El_resumen_cuenta_personal_activo_pacientes_y_casos_abiertos_por_urgencia()
    {
        _t.NuevoPsicologo("baja@test.com", Rol.Psicologo, activo: false);
        _t.NuevoPsicologo("solo-admin@test.com", Rol.Admin);
        var p1 = _t.NuevoPaciente(_ana); var p2 = _t.NuevoPaciente(_ana, "B", "C"); var p3 = _t.NuevoPaciente(_luis, "D", "E");
        await ElevarAsync(_ana, p1, UrgenciaCaso.Alta);
        await ElevarAsync(_ana, p2, UrgenciaCaso.Alta);
        var cerrado = (await ElevarAsync(_luis, p3, UrgenciaCaso.Inmediata)).Caso;
        await _casos.CerrarAsync(_directora.Id, cerrado.Id, new CasoCerrarRequest(ResultadoCaso.SinAccionAdicional, 1, null));

        var r = await _svc.ResumenAsync();

        Assert.Equal(4, r.PersonalActivo);        // ana, luis, directora, solo-admin (la dada de baja no cuenta)
        Assert.Equal(3, r.PsicologosActivos);     // solo-admin no atiende pacientes
        Assert.Equal(3, r.TotalPacientes);
        Assert.Equal(2, r.CasosAbiertos);
        Assert.Equal(2, r.CasosAbiertosPorUrgencia["Alta"]);
        Assert.Equal(0, r.CasosAbiertosPorUrgencia["Inmediata"]);
    }

    [Fact]
    public async Task Los_casos_abiertos_sin_movimiento_por_una_semana_se_destacan_y_un_movimiento_los_reactiva()
    {
        var p1 = _t.NuevoPaciente(_ana); var p2 = _t.NuevoPaciente(_ana, "B", "C");
        var viejo = (await ElevarAsync(_ana, p1, UrgenciaCaso.Media)).Caso;
        await ElevarAsync(_ana, p2, UrgenciaCaso.Media);

        _reloj.Avanzar(TimeSpan.FromDays(8));
        Assert.Equal(2, (await _svc.ResumenAsync()).CasosSinMovimiento);

        await _casos.AgregarNotaMiaAsync(_ana.Id, viejo.Id, new CasoNotaRequest("Hay novedades"));
        Assert.Equal(1, (await _svc.ResumenAsync()).CasosSinMovimiento);
    }

    [Fact]
    public async Task El_resumen_cuenta_la_actividad_de_las_ultimas_24_horas()
    {
        _aud.Registrar(_ana.Id, "login_ok");
        await _t.Db.SaveChangesAsync();
        Assert.Equal(1, (await _svc.ResumenAsync()).EventosUltimas24h);

        _reloj.Avanzar(TimeSpan.FromHours(30));
        Assert.Equal(0, (await _svc.ResumenAsync()).EventosUltimas24h);
    }

    // ---------- Pacientes ----------

    [Fact]
    public async Task La_lista_de_pacientes_muestra_a_todos_con_su_psicologo_y_sin_datos_clinicos()
    {
        var p = _t.NuevoPaciente(_ana, "Ana", "Lopez");
        p.Motivo = "ansiedad severa por examen"; p.Email = "ana@mail.com"; p.Telefono = "555";
        _t.NuevoPaciente(_luis, "Beto", "Ruiz");
        await _t.Db.SaveChangesAsync();

        var lista = await _svc.PacientesAsync(_directora.Id, null, null);

        Assert.Equal(["Lopez", "Ruiz"], lista.Select(x => x.Apellido));
        Assert.Equal("Psi", lista[0].PsicologoNombre);
        var campos = typeof(PacienteAdminDto).GetProperties().Select(x => x.Name).ToList();
        Assert.DoesNotContain("Motivo", campos);
        Assert.DoesNotContain("Email", campos);
        Assert.DoesNotContain("Telefono", campos);
        Assert.DoesNotContain("FechaNacimiento", campos);
    }

    [Fact]
    public async Task Se_puede_buscar_por_nombre_y_filtrar_por_psicologo_y_la_consulta_se_audita_sin_el_termino()
    {
        _t.NuevoPaciente(_ana, "Ana", "Lopez");
        _t.NuevoPaciente(_luis, "Anabel", "Ruiz");
        _t.NuevoPaciente(_luis, "Carlos", "Soto");

        Assert.Equal(2, (await _svc.PacientesAsync(_directora.Id, "ANA", null)).Count);
        Assert.Single(await _svc.PacientesAsync(_directora.Id, "ana", _luis.Id));
        Assert.Equal(2, (await _svc.PacientesAsync(_directora.Id, null, _luis.Id)).Count);

        var eventos = await _t.Db.EventosAuditoria.Where(e => e.Accion == "listar_pacientes_admin").ToListAsync();
        Assert.Equal(3, eventos.Count);
        Assert.All(eventos, e => Assert.DoesNotContain("ana", (e.Detalle ?? "").ToLower().Replace("psicólogo", "")));
    }

    [Fact]
    public async Task La_lista_de_pacientes_indica_cuantos_casos_abiertos_tiene_cada_uno()
    {
        var p = _t.NuevoPaciente(_ana);
        await ElevarAsync(_ana, p, UrgenciaCaso.Baja);
        var cerrado = (await ElevarAsync(_ana, p, UrgenciaCaso.Baja)).Caso;
        await _casos.CerrarAsync(_directora.Id, cerrado.Id, new CasoCerrarRequest(ResultadoCaso.Derivado, 1, null));

        Assert.Equal(1, (await _svc.PacientesAsync(_directora.Id, null, null)).Single().CasosAbiertos);
    }

    // ---------- Auditoría ----------

    private async Task SembrarEventosAsync(int n)
    {
        for (var i = 0; i < n; i++) _aud.Registrar(i % 2 == 0 ? _ana.Id : _luis.Id, i % 3 == 0 ? "login_ok" : "ver_expediente", "Paciente", i);
        await _t.Db.SaveChangesAsync();
    }

    [Fact]
    public async Task La_auditoria_pagina_por_clave_sin_repetir_ni_saltar_eventos()
    {
        await SembrarEventosAsync(25);

        var vistos = new List<long>();
        long? cursor = null;
        var paginas = 0;
        do
        {
            var pag = await _svc.AuditoriaAsync(_directora.Id, null, null, null, "ver_expediente", cursor, 5);
            Assert.True(pag.Items.Count <= 5);
            vistos.AddRange(pag.Items.Select(i => i.Id));
            cursor = pag.Siguiente;
            paginas++;
        } while (cursor != null && paginas < 20);

        Assert.Equal(vistos.Distinct().Count(), vistos.Count);
        Assert.Equal(await _t.Db.EventosAuditoria.CountAsync(e => e.Accion == "ver_expediente" && e.EntidadTipo == "Paciente"), vistos.Count);
        Assert.Equal(vistos.OrderByDescending(x => x), vistos);
    }

    [Fact]
    public async Task La_auditoria_filtra_por_actor_accion_y_fechas_y_el_limite_se_acota()
    {
        await SembrarEventosAsync(10);

        var deAna = await _svc.AuditoriaAsync(_directora.Id, null, null, _ana.Id, null, null, null);
        Assert.All(deAna.Items, i => Assert.Equal(_ana.Id, i.ActorId));
        Assert.All(deAna.Items, i => Assert.Equal("Psi", i.ActorNombre));

        var logins = await _svc.AuditoriaAsync(_directora.Id, null, null, null, "login_ok", null, null);
        Assert.All(logins.Items, i => Assert.Equal("login_ok", i.Accion));

        var futuro = await _svc.AuditoriaAsync(_directora.Id, _reloj.GetUtcNow().UtcDateTime.AddDays(1), null, null, null, null, null);
        Assert.Empty(futuro.Items);

        Assert.Single((await _svc.AuditoriaAsync(_directora.Id, null, null, null, null, null, 0)).Items); // límite mínimo 1
        Assert.True((await _svc.AuditoriaAsync(_directora.Id, null, null, null, null, null, 100000)).Items.Count <= AdminService.LimiteMaximo);
    }

    [Fact]
    public async Task Un_rango_de_fechas_invertido_se_rechaza_y_consultar_la_auditoria_queda_registrado()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.AuditoriaAsync(_directora.Id, _reloj.GetUtcNow().UtcDateTime, _reloj.GetUtcNow().UtcDateTime.AddDays(-1), null, null, null, null));

        await _svc.AuditoriaAsync(_directora.Id, null, null, null, null, null, null);

        var propio = await _t.Db.EventosAuditoria.SingleAsync(e => e.Accion == "ver_auditoria");
        Assert.Equal(_directora.Id, propio.ActorId);
    }
}
