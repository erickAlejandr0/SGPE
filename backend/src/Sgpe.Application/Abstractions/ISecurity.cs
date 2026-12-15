using Sgpe.Application.Dtos;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface ITokenService
{
    AuthResponse Crear(Psicologo psicologo);
}

/// <summary>Cifrado en reposo y sellado de integridad para el contenido del expediente.</summary>
public interface ICifradorExpediente
{
    /// <summary>Cifra el texto (AES-GCM) y lo devuelve en Base64.</summary>
    string Cifrar(string plano);

    /// <summary>Descifra; lanza <see cref="System.Security.Cryptography.CryptographicException"/> si fue alterado.</summary>
    string Descifrar(string cifrado);

    /// <summary>HMAC-SHA256 (hex en minúsculas) de los datos, con una clave distinta a la de cifrado.</summary>
    string Sellar(string datos);
}
