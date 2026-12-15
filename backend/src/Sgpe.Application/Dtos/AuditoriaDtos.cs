namespace Sgpe.Application.Dtos;

public record EventoDto(
    long Id, DateTime Fecha, int? ActorId, string? ActorNombre, string Contexto, string Accion,
    string? EntidadTipo, int? EntidadId, string? Detalle, string? Ip);
