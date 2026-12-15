using Microsoft.Extensions.Options;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;
using Sgpe.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Sgpe.Infrastructure.Security;

namespace Sgpe.Application.Tests;

public class AuthServiceTests : IDisposable
{
    private static readonly DateTime Inicio = new(2026, 6, 1, 15, 0, 0, DateTimeKind.Utc);

    private readonly TestDb _t = new();
    private readonly RelojMutable _reloj = new(Inicio);
    private readonly AuthService _svc;

    public AuthServiceTests()
    {
        var jwt = Options.Create(new JwtOptions { Key = new string('k', 40) });
        _svc = new AuthService(_t.Db, new BCryptPasswordHasher(), new JwtTokenService(jwt, _reloj), _t.Auditoria, _reloj);
    }

    private Task<AuthResponse> FallarLoginAsync(string pass = "incorrecta") =>
        _svc.LoginAsync(new LoginRequest("ana@test.com", pass));

    public void Dispose() => _t.Dispose();

    [Fact]
    public async Task Registrar_crea_psicologo_con_hash_y_devuelve_token()
    {
        var r = await _svc.RegistrarAsync(new RegisterRequest("Dra. Ana", "  ANA@Test.com ", "Clave1234"));

        Assert.False(string.IsNullOrEmpty(r.Token));
        Assert.Equal("ana@test.com", r.Psicologo.Email);
        var guardado = _t.Db.Psicologos.Single();
        Assert.NotEqual("Clave1234", guardado.PasswordHash);
    }

    [Fact]
    public async Task Registrar_con_correo_repetido_lanza_conflicto_sin_importar_mayusculas()
    {
        await _svc.RegistrarAsync(new RegisterRequest("A", "ana@test.com", "Clave1234"));

        await Assert.ThrowsAsync<ConflictException>(() =>
            _svc.RegistrarAsync(new RegisterRequest("B", "ANA@test.com", "Otra12345")));
    }

    [Fact]
    public async Task Login_correcto_devuelve_token()
    {
        await _svc.RegistrarAsync(new RegisterRequest("A", "ana@test.com", "Clave1234"));

        var r = await _svc.LoginAsync(new LoginRequest("ana@test.com", "Clave1234"));

        Assert.False(string.IsNullOrEmpty(r.Token));
    }

    [Theory]
    [InlineData("ana@test.com", "incorrecta")]
    [InlineData("nadie@test.com", "Clave1234")]
    public async Task Login_con_credenciales_invalidas_lanza_no_autorizado(string email, string pass)
    {
        await _svc.RegistrarAsync(new RegisterRequest("A", "ana@test.com", "Clave1234"));

        await Assert.ThrowsAsync<UnauthorizedAppException>(() => _svc.LoginAsync(new LoginRequest(email, pass)));
    }

    // ---------- Bloqueo, cuentas desactivadas y auditoría ----------

    [Fact]
    public async Task Cinco_intentos_fallidos_bloquean_la_cuenta_aunque_luego_se_acierte_la_clave()
    {
        await _svc.RegistrarAsync(new RegisterRequest("A", "ana@test.com", "Clave1234"));

        for (var i = 0; i < AuthService.MaxIntentosFallidos; i++)
            await Assert.ThrowsAsync<UnauthorizedAppException>(() => FallarLoginAsync());

        var ex = await Assert.ThrowsAsync<UnauthorizedAppException>(() => FallarLoginAsync("Clave1234"));
        Assert.Contains("bloqueada", ex.Message);
        Assert.Contains("15 min", ex.Message);
    }

    [Fact]
    public async Task El_bloqueo_termina_a_los_15_minutos_y_el_contador_se_reinicia()
    {
        await _svc.RegistrarAsync(new RegisterRequest("A", "ana@test.com", "Clave1234"));
        for (var i = 0; i < AuthService.MaxIntentosFallidos; i++)
            await Assert.ThrowsAsync<UnauthorizedAppException>(() => FallarLoginAsync());

        _reloj.Avanzar(AuthService.DuracionBloqueo + TimeSpan.FromSeconds(1));
        var ok = await FallarLoginAsync("Clave1234");

        Assert.False(string.IsNullOrEmpty(ok.Token));
        var cuenta = await _t.Db.Psicologos.SingleAsync();
        Assert.Equal(0, cuenta.IntentosFallidos);
        Assert.Null(cuenta.BloqueadoHasta);
    }

    [Fact]
    public async Task Un_login_correcto_reinicia_los_intentos_y_guarda_el_ultimo_acceso()
    {
        await _svc.RegistrarAsync(new RegisterRequest("A", "ana@test.com", "Clave1234"));
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => FallarLoginAsync());
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => FallarLoginAsync());

        await FallarLoginAsync("Clave1234");

        var cuenta = await _t.Db.Psicologos.SingleAsync();
        Assert.Equal(0, cuenta.IntentosFallidos);
        Assert.Equal(Inicio, cuenta.UltimoLoginEn);
    }

    [Fact]
    public async Task Una_cuenta_desactivada_no_puede_entrar_ni_con_la_clave_correcta()
    {
        await _svc.RegistrarAsync(new RegisterRequest("A", "ana@test.com", "Clave1234"));
        (await _t.Db.Psicologos.SingleAsync()).Activo = false;
        await _t.Db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<UnauthorizedAppException>(() => FallarLoginAsync("Clave1234"));

        Assert.Contains("desactivada", ex.Message);
    }

    [Fact]
    public async Task Los_accesos_fallidos_bloqueos_y_exitosos_quedan_auditados_sin_guardar_la_clave()
    {
        await _svc.RegistrarAsync(new RegisterRequest("A", "ana@test.com", "Clave1234"));
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => _svc.LoginAsync(new LoginRequest("nadie@test.com", "x")));
        for (var i = 0; i < AuthService.MaxIntentosFallidos; i++)
            await Assert.ThrowsAsync<UnauthorizedAppException>(() => FallarLoginAsync("claveSecretaMala"));
        _reloj.Avanzar(TimeSpan.FromMinutes(16));
        await FallarLoginAsync("Clave1234");

        var eventos = await _t.Db.EventosAuditoria.OrderBy(e => e.Id).ToListAsync();
        Assert.Equal(1, eventos.Count(e => e.Accion == "login_ok"));
        Assert.Equal(1, eventos.Count(e => e.Accion == "cuenta_bloqueada"));
        Assert.Equal(6, eventos.Count(e => e.Accion == "login_fallido"));
        Assert.Null(eventos.First(e => e.Accion == "login_fallido").ActorId); // correo inexistente
        Assert.All(eventos, e => Assert.DoesNotContain("claveSecretaMala", e.Detalle ?? ""));
    }

    // ---------- Cambio de contraseña ----------

    [Fact]
    public async Task Cambiar_password_valida_la_actual_apaga_la_marca_y_permite_entrar_con_la_nueva()
    {
        await _svc.RegistrarAsync(new RegisterRequest("A", "ana@test.com", "Clave1234"));
        var cuenta = await _t.Db.Psicologos.SingleAsync();
        cuenta.DebeCambiarPassword = true;
        await _t.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.CambiarPasswordAsync(cuenta.Id, new CambiarPasswordRequest("equivocada", "NuevaClave-99")));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.CambiarPasswordAsync(cuenta.Id, new CambiarPasswordRequest("Clave1234", "Clave1234")));

        var r = await _svc.CambiarPasswordAsync(cuenta.Id, new CambiarPasswordRequest("Clave1234", "NuevaClave-99"));

        Assert.False(r.Psicologo.DebeCambiarPassword);
        Assert.False((await _t.Db.Psicologos.SingleAsync()).DebeCambiarPassword);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => FallarLoginAsync("Clave1234"));
        Assert.False(string.IsNullOrEmpty((await FallarLoginAsync("NuevaClave-99")).Token));
        Assert.Contains(await _t.Db.EventosAuditoria.Select(e => e.Accion).ToListAsync(), a => a == "cambiar_password");
    }

    [Fact]
    public async Task El_perfil_y_el_token_reflejan_los_roles_y_el_cambio_pendiente()
    {
        await _svc.RegistrarAsync(new RegisterRequest("A", "ana@test.com", "Clave1234"));
        var cuenta = await _t.Db.Psicologos.SingleAsync();
        cuenta.Roles = Rol.Psicologo | Rol.Admin;
        cuenta.DebeCambiarPassword = true;
        await _t.Db.SaveChangesAsync();

        var perfil = await _svc.ObtenerAsync(cuenta.Id);

        Assert.Equal(["Psicologo", "Admin"], perfil.Roles);
        Assert.True(perfil.DebeCambiarPassword);
    }
}

/// <summary>Reloj que se puede adelantar, para probar bloqueos que vencen con el tiempo.</summary>
public sealed class RelojMutable(DateTime inicioUtc) : TimeProvider
{
    private DateTime _ahora = inicioUtc;
    public void Avanzar(TimeSpan t) => _ahora += t;
    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(_ahora, DateTimeKind.Utc));
}
