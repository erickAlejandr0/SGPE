namespace Sgpe.Application.Abstractions;

public interface IPasswordGenerator
{
    /// <summary>Contraseña temporal aleatoria (criptográficamente segura) para entregar en persona.</summary>
    string Generar();
}
