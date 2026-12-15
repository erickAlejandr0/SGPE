namespace Sgpe.Api.Tests;

/// <summary>
/// Todas las clases de prueba comparten una sola API y un solo PostgreSQL (y no pueden correr en paralelo entre sí,
/// porque la configuración viaja en variables de entorno del proceso).
/// </summary>
[CollectionDefinition(Nombre)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Nombre = "api";
}
