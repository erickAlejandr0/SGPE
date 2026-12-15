using Sgpe.Application.Abstractions;

namespace Sgpe.Api.Extensions;

/// <summary>Aporta a la auditoría la IP y el contexto (psicólogo o administración) de la petición actual.</summary>
public class ContextoSolicitud(IHttpContextAccessor accessor) : IContextoSolicitud
{
    public string? Ip => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string Contexto
    {
        get
        {
            var http = accessor.HttpContext;
            if (http is null) return "sistema";
            if (http.Request.Path.StartsWithSegments("/api/admin")) return "admin";
            return http.User.Identity?.IsAuthenticated == true ? "psicologo" : "anonimo";
        }
    }
}
