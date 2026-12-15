using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Sgpe.Api.Tests;

/// <summary>Panel de personal: alta de cuentas, credenciales temporales, roles y desactivación, contra la API real.</summary>
[Collection(ApiCollection.Nombre)]
public class PersonalApiTests(ApiFactory factory)
{
    private static JsonElement[] Elementos(JsonElement arreglo) => arreglo.EnumerateArray().ToArray();

    [Fact]
    public async Task Crear_personal_entrega_la_contrasena_temporal_una_sola_vez_y_obliga_a_cambiarla()
    {
        var directora = await Cuentas.DirectoraAsync(factory);
        var (id, email, temporal) = await Cuentas.CrearPersonalAsync(directora);
        Assert.Equal(16, temporal.Length);

        // La lista nunca vuelve a mostrar la contraseña.
        var lista = await directora.GetStringAsync("/api/admin/personal");
        Assert.DoesNotContain(temporal, lista);
        Assert.DoesNotContain("passwordTemporal", lista);

        var c = factory.CreateClient();
        var login = await c.PostAsJsonAsync("/api/auth/login", new { email, password = temporal });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cuerpo = await login.LeerAsync();
        Assert.True(cuerpo.GetProperty("psicologo").GetProperty("debeCambiarPassword").GetBoolean());
        c.Autenticar(cuerpo.GetProperty("token").GetString()!);

        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/pacientes")).StatusCode);

        var cambio = await c.PostAsJsonAsync("/api/auth/cambiar-password", new { actual = temporal, nueva = "MiClavePropia-2026" });
        Assert.Equal(HttpStatusCode.OK, cambio.StatusCode);
        c.Autenticar((await cambio.LeerAsync()).GetProperty("token").GetString()!);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/pacientes")).StatusCode);
        Assert.NotEqual(0, id);
    }

    [Fact]
    public async Task Solo_la_administracion_entra_al_panel_de_personal()
    {
        var psicologa = await Cuentas.NuevaCuentaAsync(factory);
        var directora = await Cuentas.DirectoraAsync(factory);

        Assert.Equal(HttpStatusCode.OK, (await directora.GetAsync("/api/admin/personal")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await psicologa.Cliente.GetAsync("/api/admin/personal")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await psicologa.Cliente.PostAsJsonAsync("/api/admin/personal", new { nombre = "X Y", email = "x@test.com", roles = new[] { "Admin" } })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/admin/personal")).StatusCode);
    }

    [Fact]
    public async Task Dar_y_quitar_el_rol_de_administrador_surte_efecto_de_inmediato_con_el_mismo_token()
    {
        var directora = await Cuentas.DirectoraAsync(factory);
        var colega = await Cuentas.NuevaCuentaAsync(factory);
        Assert.Equal(HttpStatusCode.Forbidden, (await colega.Cliente.GetAsync("/api/admin/personal")).StatusCode);

        var otorgar = await directora.PutAsJsonAsync($"/api/admin/personal/{colega.Id}/roles", new { roles = new[] { "Psicologo", "Admin" } });
        Assert.Equal(HttpStatusCode.OK, otorgar.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await colega.Cliente.GetAsync("/api/admin/personal")).StatusCode);

        var quitar = await directora.PutAsJsonAsync($"/api/admin/personal/{colega.Id}/roles", new { roles = new[] { "Psicologo" } });
        Assert.Equal(HttpStatusCode.OK, quitar.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await colega.Cliente.GetAsync("/api/admin/personal")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await colega.Cliente.GetAsync("/api/pacientes")).StatusCode); // sigue siendo psicólogo
    }

    [Fact]
    public async Task Desactivar_una_cuenta_corta_su_acceso_al_instante_y_reactivarla_lo_devuelve()
    {
        var directora = await Cuentas.DirectoraAsync(factory);
        var cuenta = await Cuentas.NuevaCuentaAsync(factory);

        var baja = await directora.PatchAsJsonAsync($"/api/admin/personal/{cuenta.Id}/activo", new { activo = false });
        Assert.Equal(HttpStatusCode.OK, baja.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cuenta.Cliente.GetAsync("/api/pacientes")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = cuenta.Email, password = Cuentas.Clave })).StatusCode);

        await directora.PatchAsJsonAsync($"/api/admin/personal/{cuenta.Id}/activo", new { activo = true });
        Assert.Equal(HttpStatusCode.OK,
            (await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = cuenta.Email, password = Cuentas.Clave })).StatusCode);
    }

    [Fact]
    public async Task La_directora_no_puede_quitarse_el_rol_desactivarse_ni_restablecerse_la_clave()
    {
        var directora = await Cuentas.DirectoraAsync(factory);
        var perfil = await directora.GetFromJsonAsync<JsonElement>("/api/auth/me", Cuentas.Json);
        var miId = perfil.GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.BadRequest,
            (await directora.PutAsJsonAsync($"/api/admin/personal/{miId}/roles", new { roles = new[] { "Psicologo" } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await directora.PatchAsJsonAsync($"/api/admin/personal/{miId}/activo", new { activo = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await directora.PostAsync($"/api/admin/personal/{miId}/restablecer-password", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await directora.PutAsJsonAsync($"/api/admin/personal/{miId}/roles", new { roles = Array.Empty<string>() })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await directora.PatchAsJsonAsync("/api/admin/personal/999999/activo", new { activo = false })).StatusCode);
    }

    [Fact]
    public async Task Correo_repetido_da_409_y_los_datos_invalidos_dan_400()
    {
        var directora = await Cuentas.DirectoraAsync(factory);
        var (_, email, _) = await Cuentas.CrearPersonalAsync(directora);

        Assert.Equal(HttpStatusCode.Conflict,
            (await directora.PostAsJsonAsync("/api/admin/personal", new { nombre = "Otra Persona", email = email.ToUpperInvariant(), roles = new[] { "Psicologo" } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await directora.PostAsJsonAsync("/api/admin/personal", new { nombre = "X", email = "no-es-correo", roles = new[] { "Psicologo" } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await directora.PostAsJsonAsync("/api/admin/personal", new { nombre = "Sin Roles", email = "sr@test.com", roles = Array.Empty<string>() })).StatusCode);
    }

    [Fact]
    public async Task Restablecer_la_contrasena_invalida_la_anterior_y_vuelve_a_exigir_el_cambio()
    {
        var directora = await Cuentas.DirectoraAsync(factory);
        var cuenta = await Cuentas.NuevaCuentaAsync(factory);

        var res = await directora.PostAsync($"/api/admin/personal/{cuenta.Id}/restablecer-password", null);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var nueva = (await res.LeerAsync()).GetProperty("passwordTemporal").GetString()!;

        var anonimo = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonimo.PostAsJsonAsync("/api/auth/login", new { email = cuenta.Email, password = Cuentas.Clave })).StatusCode);
        var login = await anonimo.PostAsJsonAsync("/api/auth/login", new { email = cuenta.Email, password = nueva });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.True((await login.LeerAsync()).GetProperty("psicologo").GetProperty("debeCambiarPassword").GetBoolean());
    }

    [Fact]
    public async Task El_historial_de_una_cuenta_muestra_quien_cambio_que()
    {
        var directora = await Cuentas.DirectoraAsync(factory);
        var cuenta = await Cuentas.NuevaCuentaAsync(factory);
        await directora.PutAsJsonAsync($"/api/admin/personal/{cuenta.Id}/roles", new { roles = new[] { "Psicologo", "Admin" } });
        await directora.PatchAsJsonAsync($"/api/admin/personal/{cuenta.Id}/activo", new { activo = false });

        var historial = Elementos(await directora.GetFromJsonAsync<JsonElement>($"/api/admin/personal/{cuenta.Id}/historial", Cuentas.Json));

        var acciones = historial.Select(h => h.GetProperty("accion").GetString()).ToList();
        Assert.Equal(["desactivar_cuenta", "cambiar_roles", "cambiar_password", "crear_cuenta"], acciones);
        Assert.Equal("Psicologo → Psicologo, Admin", historial[1].GetProperty("detalle").GetString());

        // Un psicólogo sin rol de administración no puede verlo.
        var psicologa = await Cuentas.NuevaCuentaAsync(factory);
        Assert.Equal(HttpStatusCode.Forbidden, (await psicologa.Cliente.GetAsync($"/api/admin/personal/{cuenta.Id}/historial")).StatusCode);
    }

    [Fact]
    public async Task La_lista_de_personal_cuenta_los_pacientes_de_cada_cuenta_y_lleva_roles_y_actividad()
    {
        var directora = await Cuentas.DirectoraAsync(factory);
        var cuenta = await Cuentas.NuevaCuentaAsync(factory);
        await cuenta.Cliente.PostAsJsonAsync("/api/pacientes", new { nombre = "Ana", apellido = "Lopez", activo = true });

        var lista = Elementos(await directora.GetFromJsonAsync<JsonElement>("/api/admin/personal", Cuentas.Json));
        var fila = lista.Single(p => p.GetProperty("id").GetInt32() == cuenta.Id);

        Assert.Equal(1, fila.GetProperty("pacientes").GetInt32());
        Assert.Equal("Psicologo", fila.GetProperty("roles")[0].GetString());
        Assert.True(fila.GetProperty("activo").GetBoolean());
        Assert.Contains(lista, p => p.GetProperty("email").GetString() == ApiFactory.AdminEmail
                                    && p.GetProperty("roles").GetArrayLength() == 2);
    }
}
