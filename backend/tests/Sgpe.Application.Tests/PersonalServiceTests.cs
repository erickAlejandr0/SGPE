using Microsoft.EntityFrameworkCore;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;
using Sgpe.Domain.Entities;
using Sgpe.Infrastructure.Security;

namespace Sgpe.Application.Tests;

public class PersonalServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly BCryptPasswordHasher _hasher = new();
    private readonly PersonalService _svc;
    private readonly Psicologo _directora;

    public PersonalServiceTests()
    {
        _svc = new PersonalService(_t.Db, _hasher, new PasswordGenerator(), _t.Auditoria);
        _directora = _t.NuevoPsicologo("directora@test.com", Rol.Psicologo | Rol.Admin);
    }

    public void Dispose() => _t.Dispose();

    private static PersonalRequest Req(string email = "ana@test.com", params Rol[] roles) =>
        new("Ana Perez", email, roles.Length == 0 ? [Rol.Psicologo] : roles);

    // ---------- Crear ----------

    [Fact]
    public async Task Crear_genera_una_contrasena_temporal_que_solo_existe_como_hash_y_exige_cambiarla()
    {
        var r = await _svc.CrearAsync(_directora.Id, Req("  ANA@Test.com "));

        Assert.Equal("ana@test.com", r.Cuenta.Email);
        Assert.Equal(["Psicologo"], r.Cuenta.Roles);
        Assert.True(r.Cuenta.DebeCambiarPassword);
        Assert.True(r.Cuenta.Activo);
        Assert.Equal(16, r.PasswordTemporal.Length);

        var guardada = await _t.Db.Psicologos.SingleAsync(p => p.Email == "ana@test.com");
        Assert.NotEqual(r.PasswordTemporal, guardada.PasswordHash);
        Assert.True(_hasher.Verify(r.PasswordTemporal, guardada.PasswordHash));
        Assert.Equal(_directora.Id, guardada.CreadoPor);
    }

    [Fact]
    public async Task Crear_puede_dar_ambos_roles_o_solo_administracion()
    {
        var dos = await _svc.CrearAsync(_directora.Id, Req("a@test.com", Rol.Psicologo, Rol.Admin));
        var soloAdmin = await _svc.CrearAsync(_directora.Id, Req("b@test.com", Rol.Admin));

        Assert.Equal(["Psicologo", "Admin"], dos.Cuenta.Roles);
        Assert.Equal(["Admin"], soloAdmin.Cuenta.Roles);
    }

    [Fact]
    public async Task Crear_rechaza_correos_repetidos_sin_importar_mayusculas_y_roles_vacios()
    {
        await _svc.CrearAsync(_directora.Id, Req("ana@test.com"));

        await Assert.ThrowsAsync<ConflictException>(() => _svc.CrearAsync(_directora.Id, Req("ANA@test.com")));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _svc.CrearAsync(_directora.Id, new PersonalRequest("X Y", "x@test.com", [])));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _svc.CrearAsync(_directora.Id, new PersonalRequest("X Y", "x@test.com", [Rol.Ninguno])));
    }

    [Fact]
    public async Task Crear_audita_sin_guardar_la_contrasena_temporal()
    {
        var r = await _svc.CrearAsync(_directora.Id, Req());

        var evento = await _t.Db.EventosAuditoria.SingleAsync(e => e.Accion == "crear_cuenta");
        Assert.Equal(_directora.Id, evento.ActorId);
        Assert.Equal(r.Cuenta.Id, evento.EntidadId);
        Assert.Equal("Psicologo", evento.Detalle);
        Assert.DoesNotContain(r.PasswordTemporal, evento.Detalle);
    }

    // ---------- Roles ----------

    [Fact]
    public async Task Cambiar_roles_otorga_y_quita_roles_y_deja_historial()
    {
        var ana = (await _svc.CrearAsync(_directora.Id, Req())).Cuenta;

        var conAdmin = await _svc.CambiarRolesAsync(_directora.Id, ana.Id, new RolesRequest([Rol.Psicologo, Rol.Admin]));
        var sinAdmin = await _svc.CambiarRolesAsync(_directora.Id, ana.Id, new RolesRequest([Rol.Psicologo]));

        Assert.Equal(["Psicologo", "Admin"], conAdmin.Roles);
        Assert.Equal(["Psicologo"], sinAdmin.Roles);
        var historial = await _svc.HistorialAsync(_directora.Id, ana.Id);
        Assert.Equal(["cambiar_roles", "cambiar_roles", "crear_cuenta"], historial.Select(h => h.Accion));
        Assert.Equal("Psicologo → Psicologo, Admin", historial[1].Detalle);
        Assert.Equal("Psi", historial[0].ActorNombre);
    }

    [Fact]
    public async Task Nadie_puede_quitarse_su_propio_rol_de_administrador_ni_dejar_la_cuenta_sin_roles()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.CambiarRolesAsync(_directora.Id, _directora.Id, new RolesRequest([Rol.Psicologo])));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.CambiarRolesAsync(_directora.Id, _directora.Id, new RolesRequest([])));
        Assert.Equal(Rol.Psicologo | Rol.Admin, (await _t.Db.Psicologos.SingleAsync(p => p.Id == _directora.Id)).Roles);
    }

    [Fact]
    public async Task No_se_puede_quitar_el_rol_al_ultimo_administrador_activo()
    {
        var otro = (await _svc.CrearAsync(_directora.Id, Req("otro@test.com", Rol.Admin))).Cuenta;
        await _svc.CambiarActivoAsync(_directora.Id, otro.Id, new ActivoRequest(false)); // un admin inactivo no cuenta

        // "otro" (aunque esté inactivo, solo es el actor de la prueba) intenta dejar a la directora sin el rol.
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.CambiarRolesAsync(otro.Id, _directora.Id, new RolesRequest([Rol.Psicologo])));

        Assert.Contains("al menos un administrador", ex.Message);
        Assert.Equal(Rol.Psicologo | Rol.Admin, (await _t.Db.Psicologos.AsNoTracking().SingleAsync(p => p.Id == _directora.Id)).Roles);
    }

    // ---------- Activar y desactivar ----------

    [Fact]
    public async Task Desactivar_y_reactivar_deja_historial_y_la_reactivacion_desbloquea()
    {
        var ana = (await _svc.CrearAsync(_directora.Id, Req())).Cuenta;
        var cuenta = await _t.Db.Psicologos.SingleAsync(p => p.Id == ana.Id);
        cuenta.BloqueadoHasta = DateTime.UtcNow.AddHours(1);
        cuenta.IntentosFallidos = 3;
        await _t.Db.SaveChangesAsync();

        var inactiva = await _svc.CambiarActivoAsync(_directora.Id, ana.Id, new ActivoRequest(false));
        var activa = await _svc.CambiarActivoAsync(_directora.Id, ana.Id, new ActivoRequest(true));

        Assert.False(inactiva.Activo);
        Assert.True(activa.Activo);
        cuenta = await _t.Db.Psicologos.AsNoTracking().SingleAsync(p => p.Id == ana.Id);
        Assert.Null(cuenta.BloqueadoHasta);
        Assert.Equal(0, cuenta.IntentosFallidos);
        Assert.Equal(["activar_cuenta", "desactivar_cuenta", "crear_cuenta"], (await _svc.HistorialAsync(_directora.Id, ana.Id)).Select(h => h.Accion));
    }

    [Fact]
    public async Task No_se_puede_desactivar_la_propia_cuenta()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.CambiarActivoAsync(_directora.Id, _directora.Id, new ActivoRequest(false)));
        Assert.True((await _t.Db.Psicologos.AsNoTracking().SingleAsync(p => p.Id == _directora.Id)).Activo);
    }

    [Fact]
    public async Task No_se_puede_desactivar_al_ultimo_administrador_activo()
    {
        var segundo = (await _svc.CrearAsync(_directora.Id, Req("seg@test.com", Rol.Admin))).Cuenta;

        // Con dos administradores activos, uno puede desactivar al otro...
        await _svc.CambiarActivoAsync(segundo.Id, _directora.Id, new ActivoRequest(false));

        // ...pero el que queda es el último y ya no se puede desactivar.
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.CambiarActivoAsync(_directora.Id, segundo.Id, new ActivoRequest(false)));
        Assert.Contains("al menos un administrador", ex.Message);
        Assert.True((await _t.Db.Psicologos.AsNoTracking().SingleAsync(p => p.Id == segundo.Id)).Activo);
    }

    // ---------- Restablecer, editar y listar ----------

    [Fact]
    public async Task Restablecer_cambia_la_clave_exige_cambiarla_y_desbloquea()
    {
        var r = await _svc.CrearAsync(_directora.Id, Req());
        var cuenta = await _t.Db.Psicologos.SingleAsync(p => p.Id == r.Cuenta.Id);
        cuenta.DebeCambiarPassword = false;
        cuenta.BloqueadoHasta = DateTime.UtcNow.AddHours(1);
        await _t.Db.SaveChangesAsync();

        var nueva = await _svc.RestablecerPasswordAsync(_directora.Id, r.Cuenta.Id);

        Assert.NotEqual(r.PasswordTemporal, nueva.PasswordTemporal);
        cuenta = await _t.Db.Psicologos.AsNoTracking().SingleAsync(p => p.Id == r.Cuenta.Id);
        Assert.True(_hasher.Verify(nueva.PasswordTemporal, cuenta.PasswordHash));
        Assert.False(_hasher.Verify(r.PasswordTemporal, cuenta.PasswordHash));
        Assert.True(cuenta.DebeCambiarPassword);
        Assert.Null(cuenta.BloqueadoHasta);
    }

    [Fact]
    public async Task Restablecer_la_propia_contrasena_no_esta_permitido()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _svc.RestablecerPasswordAsync(_directora.Id, _directora.Id));
    }

    [Fact]
    public async Task Actualizar_cambia_nombre_y_correo_y_respeta_la_unicidad()
    {
        var ana = (await _svc.CrearAsync(_directora.Id, Req("ana@test.com"))).Cuenta;
        await _svc.CrearAsync(_directora.Id, Req("luis@test.com"));

        var ok = await _svc.ActualizarAsync(_directora.Id, ana.Id, new PersonalActualizarRequest("Ana M. Perez", "ANA.PEREZ@test.com"));

        Assert.Equal("ana.perez@test.com", ok.Email);
        Assert.Equal("Ana M. Perez", ok.Nombre);
        await Assert.ThrowsAsync<ConflictException>(() =>
            _svc.ActualizarAsync(_directora.Id, ana.Id, new PersonalActualizarRequest("Ana", "luis@test.com")));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _svc.ActualizarAsync(_directora.Id, 999, new PersonalActualizarRequest("X Y", "x@test.com")));
    }

    [Fact]
    public async Task Listar_incluye_pacientes_por_cuenta_y_se_audita_la_consulta()
    {
        var ana = (await _svc.CrearAsync(_directora.Id, Req())).Cuenta;
        _t.Db.Pacientes.AddRange(
            new Paciente { PsicologoId = ana.Id, Nombre = "P", Apellido = "1" },
            new Paciente { PsicologoId = ana.Id, Nombre = "P", Apellido = "2" });
        await _t.Db.SaveChangesAsync();

        var lista = await _svc.ListarAsync(_directora.Id);

        Assert.Equal(2, lista.Single(p => p.Id == ana.Id).Pacientes);
        Assert.Equal(0, lista.Single(p => p.Id == _directora.Id).Pacientes);
        Assert.Contains(await _t.Db.EventosAuditoria.Select(e => e.Accion).ToListAsync(), a => a == "listar_personal");
    }
}
