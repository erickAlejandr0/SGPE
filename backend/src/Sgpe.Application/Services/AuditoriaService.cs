using Sgpe.Application.Abstractions;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Services;

public class AuditoriaService(IAppDbContext db, IContextoSolicitud contexto, TimeProvider reloj) : IAuditoria
{
    private const int MaxDetalle = 500;

    public void Registrar(int? actorId, string accion, string? entidadTipo = null, int? entidadId = null, string? detalle = null) =>
        db.EventosAuditoria.Add(new EventoAuditoria
        {
            Fecha = reloj.GetUtcNow().UtcDateTime,
            ActorId = actorId,
            Contexto = contexto.Contexto,
            Accion = accion,
            EntidadTipo = entidadTipo,
            EntidadId = entidadId,
            Detalle = detalle is { Length: > MaxDetalle } ? detalle[..MaxDetalle] : detalle,
            Ip = contexto.Ip
        });
}
