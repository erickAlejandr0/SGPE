using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Sgpe.Api.Tests;

/// <summary>Casos elevados a la dirección, contra la API y PostgreSQL reales.</summary>
[Collection(ApiCollection.Nombre)]
public class CasosApiTests(ApiFactory factory)
{
    private static async Task<int> PacienteAsync(HttpClient c, string nombre = "Ana")
    {
        var res = await c.PostAsJsonAsync("/api/pacientes", new { nombre, apellido = "Lopez", activo = true });
        res.EnsureSuccessStatusCode();
        return (await res.LeerAsync()).GetProperty("id").GetInt32();
    }

    private static async Task<JsonElement> ElevarAsync(HttpClient c, int pacienteId, string urgencia = "Alta")
    {
        var res = await c.PostAsJsonAsync("/api/casos", new { pacienteId, motivo = "NecesitaDerivacion", urgencia, asunto = "Requiere reunión con dirección" });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return await res.LeerAsync();
    }

    [Fact]
    public async Task Flujo_completo_la_psicologa_eleva_la_directora_gestiona_y_ambas_ven_la_trazabilidad()
    {
        var psicologa = await Cuentas.NuevaCuentaAsync(factory);
        var directora = await Cuentas.DirectoraAsync(factory);
        var caso = await ElevarAsync(psicologa.Cliente, await PacienteAsync(psicologa.Cliente));
        var id = caso.GetProperty("caso").GetProperty("id").GetInt32();
        Assert.Equal("Abierto", caso.GetProperty("caso").GetProperty("estado").GetString());

        // La directora lo ve en su bandeja y, al abrirlo, queda constancia.
        var bandeja = (await directora.GetFromJsonAsync<JsonElement>("/api/admin/casos?estado=Abierto", Cuentas.Json)).EnumerateArray();
        Assert.Contains(bandeja, c => c.GetProperty("id").GetInt32() == id);
        var detalle = await directora.GetFromJsonAsync<JsonElement>($"/api/admin/casos/{id}", Cuentas.Json);
        Assert.Equal(["Creado", "Visto"], detalle.GetProperty("eventos").EnumerateArray().Select(e => e.GetProperty("tipo").GetString()));

        var reunion = await directora.PostAsJsonAsync($"/api/admin/casos/{id}/reunion", new { fecha = DateTime.UtcNow.AddDays(2), revision = 1, texto = "Mi oficina" });
        Assert.Equal(HttpStatusCode.OK, reunion.StatusCode);
        var cierre = await directora.PostAsJsonAsync($"/api/admin/casos/{id}/cerrar", new { resultado = "Derivado", revision = 2, texto = "A bienestar" });
        Assert.Equal(HttpStatusCode.OK, cierre.StatusCode);

        // La psicóloga ve toda la línea de tiempo desde su lado.
        var suyo = await psicologa.Cliente.GetFromJsonAsync<JsonElement>($"/api/casos/{id}", Cuentas.Json);
        Assert.Equal("Cerrado", suyo.GetProperty("caso").GetProperty("estado").GetString());
        Assert.Equal(["Creado", "Visto", "ReunionProgramada", "Cerrado"],
            suyo.GetProperty("eventos").EnumerateArray().Select(e => e.GetProperty("tipo").GetString()));
    }

    [Fact]
    public async Task Un_psicologo_no_ve_los_casos_de_otro_y_no_puede_usar_las_rutas_de_administracion()
    {
        var ana = await Cuentas.NuevaCuentaAsync(factory);
        var luis = await Cuentas.NuevaCuentaAsync(factory);
        var id = (await ElevarAsync(ana.Cliente, await PacienteAsync(ana.Cliente))).GetProperty("caso").GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.NotFound, (await luis.Cliente.GetAsync($"/api/casos/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await luis.Cliente.PostAsJsonAsync($"/api/casos/{id}/notas", new { texto = "intruso" })).StatusCode);
        Assert.Empty((await luis.Cliente.GetFromJsonAsync<JsonElement>("/api/casos", Cuentas.Json)).EnumerateArray());
        Assert.Equal(HttpStatusCode.Forbidden, (await ana.Cliente.GetAsync("/api/admin/casos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ana.Cliente.GetAsync($"/api/admin/casos/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await ana.Cliente.PostAsJsonAsync($"/api/admin/casos/{id}/cerrar", new { resultado = "Derivado", revision = 1 })).StatusCode);
    }

    [Fact]
    public async Task No_se_puede_elevar_el_caso_de_un_paciente_ajeno_ni_con_datos_invalidos()
    {
        var ana = await Cuentas.NuevaCuentaAsync(factory);
        var luis = await Cuentas.NuevaCuentaAsync(factory);
        var pacienteDeAna = await PacienteAsync(ana.Cliente);

        var ajeno = await luis.Cliente.PostAsJsonAsync("/api/casos", new { pacienteId = pacienteDeAna, motivo = "Otro", urgencia = "Baja", asunto = "Asunto válido" });
        var sinAsunto = await ana.Cliente.PostAsJsonAsync("/api/casos", new { pacienteId = pacienteDeAna, motivo = "Otro", urgencia = "Baja", asunto = "" });
        var motivoInvalido = await ana.Cliente.PostAsJsonAsync("/api/casos", new { pacienteId = pacienteDeAna, motivo = "Inventado", urgencia = "Baja", asunto = "Asunto válido" });

        Assert.Equal(HttpStatusCode.NotFound, ajeno.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, sinAsunto.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, motivoInvalido.StatusCode);
    }

    [Fact]
    public async Task Dos_cambios_con_la_misma_revision_el_segundo_recibe_409()
    {
        var psicologa = await Cuentas.NuevaCuentaAsync(factory);
        var directora = await Cuentas.DirectoraAsync(factory);
        var id = (await ElevarAsync(psicologa.Cliente, await PacienteAsync(psicologa.Cliente))).GetProperty("caso").GetProperty("id").GetInt32();

        var primero = await directora.PostAsJsonAsync($"/api/admin/casos/{id}/estado", new { estado = "EnSeguimiento", revision = 1 });
        var segundo = await directora.PostAsJsonAsync($"/api/admin/casos/{id}/cerrar", new { resultado = "Derivado", revision = 1 });

        Assert.Equal(HttpStatusCode.OK, primero.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, segundo.StatusCode);
    }

    [Fact]
    public async Task Los_casos_se_auditan_sin_asunto_ni_notas_y_un_paciente_con_casos_no_se_elimina()
    {
        var psicologa = await Cuentas.NuevaCuentaAsync(factory);
        var directora = await Cuentas.DirectoraAsync(factory);
        var pacienteId = await PacienteAsync(psicologa.Cliente);
        var id = (await ElevarAsync(psicologa.Cliente, pacienteId)).GetProperty("caso").GetProperty("id").GetInt32();
        await psicologa.Cliente.PostAsJsonAsync($"/api/casos/{id}/notas", new { texto = "contenido-privado-de-la-nota" });

        Assert.Equal(HttpStatusCode.Conflict, (await psicologa.Cliente.DeleteAsync($"/api/pacientes/{pacienteId}")).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Sgpe.Infrastructure.Persistence.AppDbContext>();
        var detalles = await db.EventosAuditoria.Where(e => e.EntidadTipo == "Caso" && e.EntidadId == id).Select(e => e.Accion + "|" + e.Detalle).ToListAsync();
        Assert.Contains(detalles, d => d.StartsWith("elevar_caso"));
        Assert.Contains(detalles, d => d.StartsWith("nota_caso"));
        Assert.All(detalles, d => Assert.DoesNotContain("privado", d));
        Assert.All(detalles, d => Assert.DoesNotContain("reunión con dirección", d));
        Assert.NotNull(directora);
    }
}
