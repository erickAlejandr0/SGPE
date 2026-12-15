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
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, p.Id.ToString()),
                new Claim(ClaimTypes.Name, p.Nombre),
                new Claim(ClaimTypes.Email, p.Email)
            ],
            expires: expira,
            signingCredentials: creds);

        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), expira,
            new PsicologoDto(p.Id, p.Nombre, p.Email));
    }
}
