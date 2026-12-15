using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Sgpe.Api.Tests;

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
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
}
