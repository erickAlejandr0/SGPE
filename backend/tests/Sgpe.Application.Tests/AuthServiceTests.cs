using Microsoft.Extensions.Options;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;
using Sgpe.Infrastructure.Security;

namespace Sgpe.Application.Tests;

public class AuthServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly AuthService _svc;

    public AuthServiceTests()
    {
        var jwt = Options.Create(new JwtOptions { Key = new string('k', 40) });
        _svc = new AuthService(_t.Db, new BCryptPasswordHasher(), new JwtTokenService(jwt, TimeProvider.System));
    }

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
}
