using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Sgpe.Api.Tests;

/// <summary>Vistas globales de administración: acceso por rol, alcance y ausencia de contenido clínico.</summary>
[Collection(ApiCollection.Nombre)]
public class AdminApiTests(ApiFactory factory)
{
    private static JsonElement[] Lista(JsonElement e) => e.EnumerateArray().ToArray();

    [Theory]
    [InlineData("/api/admin/resumen")]
    [InlineData("/api/admin/pacientes")]
    [InlineData("/api/admin/auditoria")]
    [InlineData("/api/admin/casos")]
    [InlineData("/api/admin/personal")]
    public async Task Todas_las_rutas_de_administracion_exigen_el_rol_de_administrador(string ruta)
    {
        var psicologa = await Cuentas.NuevaCuentaAsync(factory);
        var directora = await Cuentas.DirectoraAsync(factory);

        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(ruta)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await psicologa.Cliente.GetAsync(ruta)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await directora.GetAsync(ruta)).StatusCode);
    }

    [Fact]
    public async Task Una_cuenta_solo_administradora_entra_a_administracion_pero_no_al_area_clinica()
    {
        var soloAdmin = await Cuentas.NuevaCuentaAsync(factory, "Admin");

        Assert.Equal(HttpStatusCode.OK, (await soloAdmin.Cliente.GetAsync("/api/admin/resumen")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await soloAdmin.Cliente.GetAsync("/api/pacientes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await soloAdmin.Cliente.GetAsync("/api/casos")).StatusCode);
    }

    [Fact]
    public async Task El_resumen_devuelve_los_totales_y_los_casos_por_urgencia()
    {
        var directora = await Cuentas.DirectoraAsync(factory);
        var psicologa = await Cuentas.NuevaCuentaAsync(factory);
        var pac = (await (await psicologa.Cliente.PostAsJsonAsync("/api/pacientes", new { nombre = "Ana", apellido = "Lopez", activo = true })).LeerAsync()).GetProperty("id").GetInt32();
        await psicologa.Cliente.PostAsJsonAsync("/api/casos", new { pacienteId = pac, motivo = "Otro", urgencia = "Inmediata", asunto = "Asunto válido" });

        var r = await directora.GetFromJsonAsync<JsonElement>("/api/admin/resumen", Cuentas.Json);

        Assert.True(r.GetProperty("personalActivo").GetInt32() >= 2);
        Assert.True(r.GetProperty("totalPacientes").GetInt32() >= 1);
        Assert.True(r.GetProperty("casosAbiertos").GetInt32() >= 1);
        Assert.True(r.GetProperty("casosAbiertosPorUrgencia").GetProperty("Inmediata").GetInt32() >= 1);
        Assert.Equal(7, r.GetProperty("diasSinMovimiento").GetInt32());
    }

    [Fact]
    public async Task La_lista_global_de_pacientes_incluye_a_todos_sin_datos_clinicos()
    {
        var directora = await Cuentas.DirectoraAsync(factory);
        var psicologa = await Cuentas.NuevaCuentaAsync(factory);
        var nombre = $"Paciente{Guid.NewGuid():N}"[..16];
        await psicologa.Cliente.PostAsJsonAsync("/api/pacientes",
            new { nombre, apellido = "Zeta", email = "p@x.com", telefono = "555", motivo = "motivo-clinico-secreto", activo = true });

        var texto = await directora.GetStringAsync($"/api/admin/pacientes?q={nombre}");
        var lista = Lista(JsonDocument.Parse(texto).RootElement);

        Assert.Single(lista);
        Assert.Equal(psicologa.Id, lista[0].GetProperty("psicologoId").GetInt32());
        Assert.DoesNotContain("motivo-clinico-secreto", texto);
        Assert.DoesNotContain("p@x.com", texto);
        Assert.False(lista[0].TryGetProperty("motivo", out _));
    }

    [Fact]
    public async Task La_directora_no_puede_abrir_pacientes_ni_expedientes_de_otros_por_las_rutas_clinicas()
    {
        var directora = await Cuentas.DirectoraAsync(factory);
        var psicologa = await Cuentas.NuevaCuentaAsync(factory);
        var pac = (await (await psicologa.Cliente.PostAsJsonAsync("/api/pacientes", new { nombre = "Ana", apellido = "Lopez", activo = true })).LeerAsync()).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.NotFound, (await directora.GetAsync($"/api/pacientes/{pac}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await directora.GetAsync($"/api/pacientes/{pac}/expediente")).StatusCode);
    }

    [Fact]
    public async Task La_auditoria_pagina_filtra_y_registra_sus_propias_consultas()
    {
        var directora = await Cuentas.DirectoraAsync(factory);
        var psicologa = await Cuentas.NuevaCuentaAsync(factory);
        await psicologa.Cliente.PostAsJsonAsync("/api/pacientes", new { nombre = "A", apellido = "B", activo = true });

        var pagina = await directora.GetFromJsonAsync<JsonElement>($"/api/admin/auditoria?actorId={psicologa.Id}&limite=2", Cuentas.Json);
        var items = Lista(pagina.GetProperty("items"));

        Assert.Equal(2, items.Length);
        Assert.All(items, i => Assert.Equal(psicologa.Id, i.GetProperty("actorId").GetInt32()));
        Assert.NotEqual(JsonValueKind.Null, pagina.GetProperty("siguiente").ValueKind);

        var siguiente = pagina.GetProperty("siguiente").GetInt64();
        var otra = await directora.GetFromJsonAsync<JsonElement>($"/api/admin/auditoria?actorId={psicologa.Id}&limite=2&antesDeId={siguiente}", Cuentas.Json);
        Assert.All(Lista(otra.GetProperty("items")), i => Assert.True(i.GetProperty("id").GetInt64() < siguiente));

        var consultas = await directora.GetFromJsonAsync<JsonElement>("/api/admin/auditoria?accion=ver_auditoria&limite=5", Cuentas.Json);
        Assert.NotEmpty(Lista(consultas.GetProperty("items")));

        Assert.Equal(HttpStatusCode.BadRequest,
            (await directora.GetAsync("/api/admin/auditoria?desde=2026-12-31&hasta=2026-01-01")).StatusCode);
    }
}
