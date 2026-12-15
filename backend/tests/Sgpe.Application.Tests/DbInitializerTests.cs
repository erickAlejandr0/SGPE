using Microsoft.EntityFrameworkCore;
using Sgpe.Domain.Entities;
using Sgpe.Infrastructure.Persistence;
using Sgpe.Infrastructure.Security;

namespace Sgpe.Application.Tests;

public class DbInitializerTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly BCryptPasswordHasher _hasher = new();

    public void Dispose() => _t.Dispose();

    private static AdminInicial Admin(string email = "Directora@Universidad.edu") =>
        new(email, "Clave-temporal-1", "Dra. Directora");

    [Fact]
    public async Task Crea_la_cuenta_de_la_directora_como_psicologa_y_administradora_con_cambio_de_clave_pendiente()
    {
        var r = await DbInitializer.SembrarAdminAsync(_t.Db, _hasher, Admin());

        Assert.Equal(ResultadoSiembraAdmin.Creado, r);
        var cuenta = await _t.Db.Psicologos.SingleAsync();
        Assert.Equal("directora@universidad.edu", cuenta.Email);
        Assert.Equal(Rol.Psicologo | Rol.Admin, cuenta.Roles);
        Assert.True(cuenta.Activo);
        Assert.True(cuenta.DebeCambiarPassword);
        Assert.True(_hasher.Verify("Clave-temporal-1", cuenta.PasswordHash));
    }

    [Fact]
    public async Task Es_idempotente_y_nunca_asciende_una_cuenta_que_ya_existia()
    {
        _t.NuevoPsicologo("directora@universidad.edu"); // alguien se registró antes con ese correo

        var r = await DbInitializer.SembrarAdminAsync(_t.Db, _hasher, Admin());
        var otra = await DbInitializer.SembrarAdminAsync(_t.Db, _hasher, Admin());

        Assert.Equal(ResultadoSiembraAdmin.YaExistia, r);
        Assert.Equal(ResultadoSiembraAdmin.YaExistia, otra);
        var cuenta = await _t.Db.Psicologos.SingleAsync();
        Assert.Equal(Rol.Psicologo, cuenta.Roles);
        Assert.False(cuenta.DebeCambiarPassword);
        Assert.False(_hasher.Verify("Clave-temporal-1", cuenta.PasswordHash));
    }

    [Fact]
    public async Task El_usuario_demo_es_psicologa_y_administradora()
    {
        await DbInitializer.SembrarDemoAsync(_t.Db, _hasher);

        var demo = await _t.Db.Psicologos.SingleAsync(p => p.Email == DbInitializer.DemoEmail);
        Assert.Equal(Rol.Psicologo | Rol.Admin, demo.Roles);
    }
}
