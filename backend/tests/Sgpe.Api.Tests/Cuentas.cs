using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Sgpe.Api.Tests;

/// <summary>Una cuenta lista para usar: ya cambió su contraseña temporal y su cliente HTTP lleva el token.</summary>
public record Cuenta(HttpClient Cliente, string Email, int Id, string TokenInicial);

/// <summary>
/// Ayudantes de las pruebas de integración. El registro público ya no existe, así que todas las cuentas
/// las crea la directora (sembrada al arrancar) por el panel de personal, igual que en producción.
/// </summary>
public static class Cuentas
{
    public const string Clave = "Clave1234!";
    private const string ClaveDirectora = "Directora-2026-Nueva";
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly SemaphoreSlim Candado = new(1, 1);
    private static string? _tokenDirectora;

    public static void Autenticar(this HttpClient c, string token) =>
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    public static async Task<JsonElement> LeerAsync(this HttpResponseMessage res) =>
        await res.Content.ReadFromJsonAsync<JsonElement>(Json);

    /// <summary>Cliente autenticado como la directora (psicóloga y administradora).</summary>
    public static async Task<HttpClient> DirectoraAsync(ApiFactory f)
    {
        await Candado.WaitAsync();
        try
        {
            if (_tokenDirectora is null)
            {
                var anonimo = f.CreateClient();
                // La primera vez entra con la contraseña temporal de la siembra y la cambia; después ya usa la nueva.
                var res = await anonimo.PostAsJsonAsync("/api/auth/login", new { email = ApiFactory.AdminEmail, password = ClaveDirectora });
                if (!res.IsSuccessStatusCode)
                {
                    res = await anonimo.PostAsJsonAsync("/api/auth/login", new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPasswordTemporal });
                    res.EnsureSuccessStatusCode();
                    anonimo.Autenticar((await res.LeerAsync()).GetProperty("token").GetString()!);
                    res = await anonimo.PostAsJsonAsync("/api/auth/cambiar-password", new { actual = ApiFactory.AdminPasswordTemporal, nueva = ClaveDirectora });
                    res.EnsureSuccessStatusCode();
                }
                _tokenDirectora = (await res.LeerAsync()).GetProperty("token").GetString();
            }
        }
        finally { Candado.Release(); }

        var c = f.CreateClient();
        c.Autenticar(_tokenDirectora!);
        return c;
    }

    /// <summary>La directora crea una cuenta y devuelve la respuesta con la contraseña temporal.</summary>
    public static async Task<(int Id, string Email, string PasswordTemporal)> CrearPersonalAsync(HttpClient directora, params string[] roles)
    {
        var email = $"{Guid.NewGuid():N}@test.com";
        var res = await directora.PostAsJsonAsync("/api/admin/personal",
            new { nombre = "Dr. Test", email, roles = roles.Length == 0 ? ["Psicologo"] : roles });
        res.EnsureSuccessStatusCode();
        var cuerpo = await res.LeerAsync();
        return (cuerpo.GetProperty("cuenta").GetProperty("id").GetInt32(), email, cuerpo.GetProperty("passwordTemporal").GetString()!);
    }

    /// <summary>Crea una cuenta, entra con la temporal y la cambia por <see cref="Clave"/>: queda lista para usarse.</summary>
    public static async Task<Cuenta> NuevaCuentaAsync(ApiFactory f, params string[] roles)
    {
        var directora = await DirectoraAsync(f);
        var (id, email, temporal) = await CrearPersonalAsync(directora, roles);

        var c = f.CreateClient();
        var login = await c.PostAsJsonAsync("/api/auth/login", new { email, password = temporal });
        login.EnsureSuccessStatusCode();
        c.Autenticar((await login.LeerAsync()).GetProperty("token").GetString()!);

        var cambio = await c.PostAsJsonAsync("/api/auth/cambiar-password", new { actual = temporal, nueva = Clave });
        cambio.EnsureSuccessStatusCode();
        var token = (await cambio.LeerAsync()).GetProperty("token").GetString()!;
        c.Autenticar(token);
        return new Cuenta(c, email, id, token);
    }
}
