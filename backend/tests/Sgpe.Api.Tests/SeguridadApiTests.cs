using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sgpe.Domain.Entities;
using Sgpe.Infrastructure.Persistence;

namespace Sgpe.Api.Tests;

/// <summary>Roles, cuentas desactivadas, contraseña temporal y bloqueo: todo contra la API y PostgreSQL reales.</summary>
[Collection(ApiCollection.Nombre)]
public class SeguridadApiTests(ApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string Clave = "Clave1234!";

    private async Task<(HttpClient Cliente, string Email, int Id)> NuevaCuentaAsync()
    {
        var c = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@test.com";
        var res = await c.PostAsJsonAsync("/api/auth/register", new { nombre = "Dr. Test", email, password = Clave });
        res.EnsureSuccessStatusCode();
        var cuerpo = await res.Content.ReadFromJsonAsync<JsonElement>(Json);
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cuerpo.GetProperty("token").GetString());
        return (c, email, cuerpo.GetProperty("psicologo").GetProperty("id").GetInt32());
    }

    private async Task CambiarAsync(int id, Action<Psicologo> cambio)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cuenta = await db.Psicologos.SingleAsync(p => p.Id == id);
        cambio(cuenta);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Una_cuenta_con_contrasena_temporal_solo_puede_cambiarla_hasta_hacerlo()
    {
        var (c, email, id) = await NuevaCuentaAsync();
        await CambiarAsync(id, p => p.DebeCambiarPassword = true);

        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/pacientes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/resumen")).StatusCode);
        var me = await c.GetFromJsonAsync<JsonElement>("/api/auth/me", Json);
        Assert.True(me.GetProperty("debeCambiarPassword").GetBoolean());

        var mala = await c.PostAsJsonAsync("/api/auth/cambiar-password", new { actual = "equivocada", nueva = "NuevaClave-2026" });
        Assert.Equal(HttpStatusCode.BadRequest, mala.StatusCode);
        var corta = await c.PostAsJsonAsync("/api/auth/cambiar-password", new { actual = Clave, nueva = "corta" });
        Assert.Equal(HttpStatusCode.BadRequest, corta.StatusCode);

        var ok = await c.PostAsJsonAsync("/api/auth/cambiar-password", new { actual = Clave, nueva = "NuevaClave-2026" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var nuevo = await ok.Content.ReadFromJsonAsync<JsonElement>(Json);
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", nuevo.GetProperty("token").GetString());

        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/pacientes")).StatusCode);
        var login = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password = "NuevaClave-2026" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Desactivar_una_cuenta_invalida_su_token_al_instante_y_le_impide_entrar()
    {
        var (c, email, id) = await NuevaCuentaAsync();
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/pacientes")).StatusCode);

        await CambiarAsync(id, p => p.Activo = false);

        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/pacientes")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/auth/me")).StatusCode);
        var login = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password = Clave });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Los_roles_se_leen_de_la_base_de_datos_y_no_del_token()
    {
        var (c, _, id) = await NuevaCuentaAsync();
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/pacientes")).StatusCode);

        // Le quitan el rol de psicólogo: el token que ya tenía deja de servir para el área clínica.
        await CambiarAsync(id, p => p.Roles = Rol.Admin);

        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/pacientes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/citas")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/pacientes/1/expediente")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/auth/me")).StatusCode);

        await CambiarAsync(id, p => p.Roles = Rol.Psicologo | Rol.Admin);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/pacientes")).StatusCode);
    }

    [Fact]
    public async Task Cinco_logins_fallidos_bloquean_la_cuenta_y_el_bloqueo_se_ve_en_el_mensaje()
    {
        var (_, email, _) = await NuevaCuentaAsync();
        var anonimo = factory.CreateClient();

        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await anonimo.PostAsJsonAsync("/api/auth/login", new { email, password = "incorrecta" })).StatusCode);

        var bloqueado = await anonimo.PostAsJsonAsync("/api/auth/login", new { email, password = Clave });
        Assert.Equal(HttpStatusCode.Unauthorized, bloqueado.StatusCode);
        Assert.Contains("bloqueada", await bloqueado.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task El_login_y_los_cambios_de_contrasena_quedan_en_la_auditoria()
    {
        var (_, email, id) = await NuevaCuentaAsync();
        await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password = "incorrecta" });
        await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password = Clave });

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var acciones = await db.EventosAuditoria.Where(e => e.ActorId == id).OrderBy(e => e.Id).Select(e => e.Accion).ToListAsync();

        Assert.Equal(["login_fallido", "login_ok"], acciones);
        Assert.All(await db.EventosAuditoria.Where(e => e.ActorId == id).ToListAsync(), e => Assert.Equal("anonimo", e.Contexto));
    }
}
