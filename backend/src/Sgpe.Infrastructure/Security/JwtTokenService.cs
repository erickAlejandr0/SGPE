using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Sgpe.Application.Abstractions;
using Sgpe.Application.Dtos;
using Sgpe.Domain.Entities;

namespace Sgpe.Infrastructure.Security;

public class JwtOptions
{
    public const string Seccion = "Jwt";

    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "sgpe";
    public int ExpiraHoras { get; set; } = 8;
}

public class JwtTokenService(IOptions<JwtOptions> options, TimeProvider reloj) : ITokenService
{
    private readonly JwtOptions _o = options.Value;

    public AuthResponse Crear(Psicologo p)
    {
        var expira = reloj.GetUtcNow().UtcDateTime.AddHours(_o.ExpiraHoras);
        var creds = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_o.Key)), SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _o.Issuer,
            audience: _o.Issuer,
            claims: Claims(p),
            expires: expira,
            signingCredentials: creds);

        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), expira,
            PsicologoDto.De(p));
    }

    // Los roles viajan en el token solo como referencia: la API los vuelve a leer de la base de datos en cada petición.
    private static List<Claim> Claims(Psicologo p)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, p.Id.ToString()),
            new(ClaimTypes.Name, p.Nombre),
            new(ClaimTypes.Email, p.Email)
        };
        claims.AddRange(p.Roles.Nombres().Select(r => new Claim(ClaimTypes.Role, r)));
        if (p.DebeCambiarPassword) claims.Add(new Claim("cpw", "1"));
        return claims;
    }
}
