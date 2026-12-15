using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Sgpe.Application.Abstractions;

namespace Sgpe.Infrastructure.Security;

public class ExpedienteOptions
{
    public const string Seccion = "Expedientes";

    /// <summary>Clave maestra (mínimo 32 caracteres). Si se pierde, el contenido cifrado no se puede recuperar.</summary>
    public string Key { get; set; } = "";
}

/// <summary>AES-256-GCM para el contenido y HMAC-SHA256 para el sello; ambas claves se derivan de la clave maestra con HKDF.</summary>
public sealed class AesGcmCifrador : ICifradorExpediente
{
    private const byte Version = 1;
    private const int NonceLen = 12, TagLen = 16;

    private readonly byte[] _claveCifrado;
    private readonly byte[] _claveSello;

    public AesGcmCifrador(IOptions<ExpedienteOptions> opciones)
    {
        var ikm = Encoding.UTF8.GetBytes(opciones.Value.Key);
        _claveCifrado = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 32, info: "sgpe-expediente-cifrado"u8.ToArray());
        _claveSello = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 32, info: "sgpe-expediente-sello"u8.ToArray());
    }

    public string Cifrar(string plano)
    {
        var datos = Encoding.UTF8.GetBytes(plano);
        var salida = new byte[1 + NonceLen + TagLen + datos.Length];
        salida[0] = Version;
        var nonce = salida.AsSpan(1, NonceLen);
        var tag = salida.AsSpan(1 + NonceLen, TagLen);
        var cifrado = salida.AsSpan(1 + NonceLen + TagLen);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(_claveCifrado, TagLen);
        aes.Encrypt(nonce, datos, cifrado, tag);
        return Convert.ToBase64String(salida);
    }

    public string Descifrar(string cifrado)
    {
        var bytes = Convert.FromBase64String(cifrado);
        if (bytes.Length < 1 + NonceLen + TagLen || bytes[0] != Version)
            throw new CryptographicException("Formato de contenido cifrado no válido.");

        var nonce = bytes.AsSpan(1, NonceLen);
        var tag = bytes.AsSpan(1 + NonceLen, TagLen);
        var datosCifrados = bytes.AsSpan(1 + NonceLen + TagLen);
        var plano = new byte[datosCifrados.Length];

        using var aes = new AesGcm(_claveCifrado, TagLen);
        aes.Decrypt(nonce, datosCifrados, tag, plano);
        return Encoding.UTF8.GetString(plano);
    }

    public string Sellar(string datos) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(_claveSello, Encoding.UTF8.GetBytes(datos)));
}
