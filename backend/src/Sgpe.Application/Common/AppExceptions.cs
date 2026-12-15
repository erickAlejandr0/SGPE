namespace Sgpe.Application.Common;

/// <summary>Errores de negocio; la capa Api los traduce a códigos HTTP.</summary>
public abstract class AppException(string message) : Exception(message);

public class NotFoundException(string message = "No se encontró el recurso.") : AppException(message);
public class ConflictException(string message) : AppException(message);
public class BusinessRuleException(string message) : AppException(message);
public class UnauthorizedAppException(string message) : AppException(message);
