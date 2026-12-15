using System.Web;

namespace Sgpe.Infrastructure.Persistence;

public static class ConnectionStringHelper
{
    /// <summary>
    /// Acepta tanto el formato de Npgsql ("Host=...;Database=...") como una URL estilo
    /// "postgresql://usuario:clave@host/db?sslmode=require" (la que entrega Neon) y devuelve formato Npgsql.
    /// </summary>
    public static string Normalizar(string valor)
    {
        if (!valor.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !valor.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return valor;

        var uri = new Uri(valor);
        var userInfo = uri.UserInfo.Split(':', 2);
        var ssl = HttpUtility.ParseQueryString(uri.Query)["sslmode"] ?? "require";

        return $"Host={uri.Host};Port={(uri.Port > 0 ? uri.Port : 5432)};" +
               $"Database={uri.AbsolutePath.TrimStart('/')};" +
               $"Username={Uri.UnescapeDataString(userInfo[0])};" +
               $"Password={(userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "")};" +
               $"SSL Mode={ssl switch { "disable" => "Disable", "prefer" => "Prefer", _ => "Require" }}";
    }
}
