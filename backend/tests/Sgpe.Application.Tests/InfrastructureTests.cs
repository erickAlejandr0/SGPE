using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Sgpe.Domain.Entities;
using Sgpe.Infrastructure.Persistence;
using Sgpe.Infrastructure.Security;

namespace Sgpe.Application.Tests;

public class InfrastructureTests
{
    [Fact]
    public void ConnectionString_convierte_la_url_de_neon_al_formato_npgsql()
    {
        var r = ConnectionStringHelper.Normalizar("postgresql://usr:p%40ss@ep-abc.neon.tech/neondb?sslmode=require");

        Assert.Equal("Host=ep-abc.neon.tech;Port=5432;Database=neondb;Username=usr;Password=p@ss;SSL Mode=Require", r);
    }

    [Fact]
    public void ConnectionString_deja_intacto_el_formato_npgsql()
    {
        const string c = "Host=localhost;Database=sgpe;Username=postgres;Password=x";
        Assert.Equal(c, ConnectionStringHelper.Normalizar(c));
    }

    [Fact]
    public void Hasher_verifica_la_clave_correcta_y_rechaza_la_incorrecta()
    {
        var h = new BCryptPasswordHasher();
        var hash = h.Hash("Secreta123");

        Assert.True(h.Verify("Secreta123", hash));
        Assert.False(h.Verify("otra", hash));
    }

    [Fact]
    public void Jwt_incluye_el_id_del_psicologo_y_expira_segun_la_configuracion()
    {
        var svc = new JwtTokenService(Options.Create(new JwtOptions { Key = new string('k', 40), ExpiraHoras = 2 }), TimeProvider.System);

        var r = svc.Crear(new Psicologo { Id = 42, Nombre = "A", Email = "a@a.com" });

        var token = new JwtSecurityTokenHandler().ReadJwtToken(r.Token);
        Assert.Equal("42", token.Claims.First(c => c.Type == ClaimTypes.NameIdentifier || c.Type == "nameid").Value);
        Assert.InRange((r.ExpiraEn - DateTime.UtcNow).TotalMinutes, 118, 121);
    }

    [Fact]
    public void Jwt_lleva_un_claim_por_rol_y_la_marca_de_cambio_de_clave_pendiente()
    {
        var svc = new JwtTokenService(Options.Create(new JwtOptions { Key = new string('k', 40) }), TimeProvider.System);

        var dir = new JwtSecurityTokenHandler().ReadJwtToken(svc.Crear(
            new Psicologo { Id = 1, Nombre = "D", Email = "d@d.com", Roles = Rol.Psicologo | Rol.Admin, DebeCambiarPassword = true }).Token);
        var normal = new JwtSecurityTokenHandler().ReadJwtToken(svc.Crear(
            new Psicologo { Id = 2, Nombre = "P", Email = "p@p.com" }).Token);

        Assert.Equal(["Psicologo", "Admin"], dir.Claims.Where(c => c.Type is "role" or ClaimTypes.Role).Select(c => c.Value));
        Assert.Contains(dir.Claims, c => c.Type == "cpw" && c.Value == "1");
        Assert.Equal(["Psicologo"], normal.Claims.Where(c => c.Type is "role" or ClaimTypes.Role).Select(c => c.Value));
        Assert.DoesNotContain(normal.Claims, c => c.Type == "cpw");
    }

    [Fact]
    public void El_generador_de_contrasenas_temporales_produce_claves_largas_variadas_y_sin_caracteres_ambiguos()
    {
        var g = new PasswordGenerator();
        var claves = Enumerable.Range(0, 200).Select(_ => g.Generar()).ToList();

        Assert.All(claves, c =>
        {
            Assert.Equal(16, c.Length);
            Assert.Contains(c, char.IsUpper);
            Assert.Contains(c, char.IsLower);
            Assert.Contains(c, char.IsDigit);
            Assert.DoesNotContain(c, ch => "0O1lI".Contains(ch));
        });
        Assert.Equal(200, claves.Distinct().Count());
    }
}
