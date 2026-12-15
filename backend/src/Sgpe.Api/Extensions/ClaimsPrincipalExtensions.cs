using System.Security.Claims;

namespace Sgpe.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id del psicólogo autenticado (claim del JWT).</summary>
    public static int PsicologoId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
