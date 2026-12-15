using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sgpe.Infrastructure.Persistence;

namespace Sgpe.Api.Tests;

[Collection(ApiCollection.Nombre)]
public class ApiTests(ApiFactory factory)
{
    private record Auth(string Token);
    private record Creado(int Id);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Registra un psicólogo nuevo y devuelve un cliente ya autenticado.</summary>
    private async Task<HttpClient> ClienteAutenticadoAsync()
    {
        var c = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@test.com";
        var res = await c.PostAsJsonAsync("/api/auth/register", new { nombre = "Dr. Test", email, password = "Clave1234!" });
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<Auth>(Json);
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        return c;
    }

    private static async Task<int> CrearPacienteAsync(HttpClient c, string nombre = "Ana")
    {
        var res = await c.PostAsJsonAsync("/api/pacientes", new { nombre, apellido = "Lopez", activo = true });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<Creado>(Json))!.Id;
    }

    private static object Cita(int pacienteId, string inicioUtc, string estado = "Programada") =>
        new { pacienteId, inicio = inicioUtc, duracionMin = 50, estado, notas = (string?)null };

    [Fact]
    public async Task Health_responde_ok_y_las_rutas_api_desconocidas_dan_404()
    {
        var c = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/no-existe")).StatusCode);
    }

    [Fact]
    public async Task Endpoints_protegidos_exigen_token()
    {
        var c = factory.CreateClient();

        foreach (var ruta in new[] { "/api/pacientes", "/api/citas", "/api/resumen", "/api/auth/me" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync(ruta)).StatusCode);
    }

    [Fact]
    public async Task Login_con_clave_incorrecta_da_401_y_con_la_correcta_devuelve_token()
    {
        var c = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@test.com";
        await c.PostAsJsonAsync("/api/auth/register", new { nombre = "Dr. Test", email, password = "Clave1234!" });

        var mal = await c.PostAsJsonAsync("/api/auth/login", new { email, password = "incorrecta" });
        var bien = await c.PostAsJsonAsync("/api/auth/login", new { email, password = "Clave1234!" });

        Assert.Equal(HttpStatusCode.Unauthorized, mal.StatusCode);
        Assert.Equal(HttpStatusCode.OK, bien.StatusCode);
    }

    [Fact]
    public async Task Registro_duplicado_da_409_y_validacion_da_400()
    {
        var c = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@test.com";
        var cuerpo = new { nombre = "Dr. Test", email, password = "Clave1234!" };
        await c.PostAsJsonAsync("/api/auth/register", cuerpo);

        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/auth/register", cuerpo)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await c.PostAsJsonAsync("/api/auth/register", new { nombre = "X", email = "no-es-correo", password = "123" })).StatusCode);
    }

    [Fact]
    public async Task Flujo_completo_de_paciente_y_cita()
    {
        var c = await ClienteAutenticadoAsync();
        var pacienteId = await CrearPacienteAsync(c);

        var crear = await c.PostAsJsonAsync("/api/citas", Cita(pacienteId, "2030-01-10T15:00:00Z"));
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var citaId = (await crear.Content.ReadFromJsonAsync<Creado>(Json))!.Id;

        var lista = await c.GetFromJsonAsync<JsonElement>("/api/citas", Json);
        Assert.Equal(1, lista.GetArrayLength());
        Assert.Equal("Ana Lopez", lista[0].GetProperty("pacienteNombre").GetString());

        var resumen = await c.GetFromJsonAsync<JsonElement>("/api/resumen", Json);
        Assert.Equal(1, resumen.GetProperty("pacientesActivos").GetInt32());
        Assert.Equal(1, resumen.GetProperty("citasPendientes").GetInt32());

        Assert.Equal(HttpStatusCode.NoContent, (await c.DeleteAsync($"/api/citas/{citaId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await c.DeleteAsync($"/api/pacientes/{pacienteId}")).StatusCode);
    }

    [Fact]
    public async Task Citas_traslapadas_dan_409_y_el_enum_viaja_como_texto()
    {
        var c = await ClienteAutenticadoAsync();
        var p = await CrearPacienteAsync(c);
        await c.PostAsJsonAsync("/api/citas", Cita(p, "2030-02-10T15:00:00Z"));

        var choque = await c.PostAsJsonAsync("/api/citas", Cita(p, "2030-02-10T15:30:00Z"));
        var cancelada = await c.PostAsJsonAsync("/api/citas", Cita(p, "2030-02-10T15:30:00Z", "Cancelada"));

        Assert.Equal(HttpStatusCode.Conflict, choque.StatusCode);
        Assert.Equal(HttpStatusCode.Created, cancelada.StatusCode);
        Assert.Equal("Cancelada", (await cancelada.Content.ReadFromJsonAsync<JsonElement>(Json)).GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Un_psicologo_no_accede_a_los_datos_de_otro()
    {
        var a = await ClienteAutenticadoAsync();
        var b = await ClienteAutenticadoAsync();
        var pacienteDeA = await CrearPacienteAsync(a);

        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/pacientes/{pacienteDeA}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync($"/api/pacientes/{pacienteDeA}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await b.PostAsJsonAsync("/api/citas", Cita(pacienteDeA, "2030-03-10T15:00:00Z"))).StatusCode);
        Assert.Equal(0, (await b.GetFromJsonAsync<JsonElement>("/api/pacientes", Json)).GetArrayLength());
    }

    // ---------- Expediente clínico ----------

    private static async Task<JsonElement> CrearEntradaAsync(HttpClient c, int pacienteId, string texto = "Paciente refiere ansiedad.")
    {
        var res = await c.PostAsJsonAsync($"/api/pacientes/{pacienteId}/expediente/entradas",
            new { tipo = "NotaSesion", titulo = "Sesión 1", texto });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return await res.Content.ReadFromJsonAsync<JsonElement>(Json);
    }

    [Fact]
    public async Task Expediente_flujo_completo_borrador_firma_correccion_restauracion_y_verificacion()
    {
        var c = await ClienteAutenticadoAsync();
        var pacienteId = await CrearPacienteAsync(c);

        var e = await CrearEntradaAsync(c, pacienteId);
        var id = e.GetProperty("id").GetInt32();
        Assert.Equal("Borrador", e.GetProperty("estado").GetString());

        // Borrador: se edita en el sitio.
        var editada = await c.PutAsJsonAsync($"/api/entradas/{id}",
            new { titulo = "Sesión 1", texto = "Texto definitivo", revisionBase = e.GetProperty("revision").GetInt32() });
        Assert.Equal(HttpStatusCode.OK, editada.StatusCode);
        var rev = (await editada.Content.ReadFromJsonAsync<JsonElement>(Json)).GetProperty("revision").GetInt32();

        // Firmar y corregir.
        var firmada = await c.PostAsJsonAsync($"/api/entradas/{id}/firmar", new { revisionBase = rev });
        Assert.Equal(HttpStatusCode.OK, firmada.StatusCode);
        rev = (await firmada.Content.ReadFromJsonAsync<JsonElement>(Json)).GetProperty("revision").GetInt32();

        var sinMotivo = await c.PutAsJsonAsync($"/api/entradas/{id}", new { titulo = "Sesión 1", texto = "Corregido", revisionBase = rev });
        Assert.Equal(HttpStatusCode.BadRequest, sinMotivo.StatusCode);

        var corregida = await c.PutAsJsonAsync($"/api/entradas/{id}",
            new { titulo = "Sesión 1", texto = "Corregido", revisionBase = rev, motivo = "Error de captura" });
        Assert.Equal(HttpStatusCode.OK, corregida.StatusCode);
        var dtoCorregida = await corregida.Content.ReadFromJsonAsync<JsonElement>(Json);
        Assert.Equal(2, dtoCorregida.GetProperty("versionActual").GetInt32());

        // Editar con la revisión anterior = otra pestaña que no se enteró.
        var obsoleta = await c.PutAsJsonAsync($"/api/entradas/{id}",
            new { titulo = "Sesión 1", texto = "Otro", revisionBase = rev, motivo = "x" });
        Assert.Equal(HttpStatusCode.Conflict, obsoleta.StatusCode);

        // Historial: la versión 1 sigue intacta.
        var versiones = await c.GetFromJsonAsync<JsonElement>($"/api/entradas/{id}/versiones", Json);
        Assert.Equal(2, versiones.GetArrayLength());
        Assert.Equal("Texto definitivo", versiones[0].GetProperty("texto").GetString());
        Assert.Equal("Corregido", versiones[1].GetProperty("texto").GetString());

        // Restaurar la v1 crea la v3.
        var restaurada = await c.PostAsJsonAsync($"/api/entradas/{id}/versiones/1/restaurar",
            new { revisionBase = dtoCorregida.GetProperty("revision").GetInt32() });
        Assert.Equal(HttpStatusCode.OK, restaurada.StatusCode);
        var dtoRestaurada = await restaurada.Content.ReadFromJsonAsync<JsonElement>(Json);
        Assert.Equal(3, dtoRestaurada.GetProperty("versionActual").GetInt32());
        Assert.Equal("Texto definitivo", dtoRestaurada.GetProperty("texto").GetString());

        var verificacion = await c.GetFromJsonAsync<JsonElement>($"/api/entradas/{id}/verificar", Json);
        Assert.True(verificacion.GetProperty("integra").GetBoolean());
        Assert.Equal(3, verificacion.GetProperty("versionesRevisadas").GetInt32());

        var expediente = await c.GetFromJsonAsync<JsonElement>($"/api/pacientes/{pacienteId}/expediente", Json);
        Assert.Equal(1, expediente.GetProperty("entradas").GetArrayLength());
    }

    [Fact]
    public async Task Expediente_no_se_borra_ni_se_elimina_el_paciente_que_lo_tiene()
    {
        var c = await ClienteAutenticadoAsync();
        var pacienteId = await CrearPacienteAsync(c);
        var id = (await CrearEntradaAsync(c, pacienteId)).GetProperty("id").GetInt32();

        var borrar = await c.DeleteAsync($"/api/entradas/{id}");

        Assert.Contains(borrar.StatusCode, new[] { HttpStatusCode.MethodNotAllowed, HttpStatusCode.NotFound });
        Assert.Equal(HttpStatusCode.Conflict, (await c.DeleteAsync($"/api/pacientes/{pacienteId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/api/entradas/{id}")).StatusCode);
    }

    [Fact]
    public async Task Expediente_es_privado_de_cada_psicologo_y_exige_token()
    {
        var a = await ClienteAutenticadoAsync();
        var b = await ClienteAutenticadoAsync();
        var pacienteDeA = await CrearPacienteAsync(a);
        var id = (await CrearEntradaAsync(a, pacienteDeA)).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/pacientes/{pacienteDeA}/expediente")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/entradas/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/entradas/{id}/versiones")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await b.PostAsJsonAsync($"/api/pacientes/{pacienteDeA}/expediente/entradas",
                new { tipo = "NotaSesion", titulo = "x", texto = "y" })).StatusCode);

        var anonimo = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync($"/api/pacientes/{pacienteDeA}/expediente")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync($"/api/entradas/{id}")).StatusCode);
    }

    [Fact]
    public async Task Expediente_se_guarda_cifrado_y_la_verificacion_detecta_alteraciones_en_la_bd()
    {
        var c = await ClienteAutenticadoAsync();
        var pacienteId = await CrearPacienteAsync(c);
        var id = (await CrearEntradaAsync(c, pacienteId, "frase-clinica-unica-9f3a")).GetProperty("id").GetInt32();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var version = await db.Versiones.SingleAsync(v => v.EntradaId == id);
        Assert.DoesNotContain("frase-clinica-unica-9f3a", version.ContenidoCifrado);

        var antes = await c.GetFromJsonAsync<JsonElement>($"/api/entradas/{id}/verificar", Json);
        Assert.True(antes.GetProperty("integra").GetBoolean());

        version.Motivo = "alterado directamente en la base de datos";
        await db.SaveChangesAsync();

        var despues = await c.GetFromJsonAsync<JsonElement>($"/api/entradas/{id}/verificar", Json);
        Assert.False(despues.GetProperty("integra").GetBoolean());
        Assert.Equal(1, despues.GetProperty("versionInvalida").GetInt32());
    }
}
