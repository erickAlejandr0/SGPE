using Sgpe.Api.Extensions;
using Sgpe.Api.Middleware;
using Sgpe.Application;
using Sgpe.Infrastructure;
using Sgpe.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Render (y otros hosts) indican el puerto mediante la variable PORT.
if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } port)
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddJwtAuthentication(builder.Configuration)
    .AddAuthRateLimiting(builder.Configuration)
    .AddApiServices();

// En desarrollo el front usa el proxy de Vite; solo hace falta CORS si se define Cors:Origins.
var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>();
if (origins is { Length: > 0 })
    builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Cuenta inicial de la directora: Admin__Email + Admin__Password (mínimo 10 caracteres, se cambia en el primer ingreso).
var adminEmail = app.Configuration["Admin:Email"];
var adminPassword = app.Configuration["Admin:Password"];
AdminInicial? admin = null;
if (!string.IsNullOrWhiteSpace(adminEmail) || !string.IsNullOrWhiteSpace(adminPassword))
{
    if (string.IsNullOrWhiteSpace(adminEmail) || adminPassword is not { Length: >= 10 })
        throw new InvalidOperationException("Admin:Email y Admin:Password (mínimo 10 caracteres) deben definirse juntos.");
    admin = new AdminInicial(adminEmail.Trim(), adminPassword, app.Configuration["Admin:Nombre"] ?? "Dirección");
}

await app.Services.InicializarBaseDeDatosAsync(app.Configuration.GetValue<bool>("Seed:Demo"), admin);

app.UseExceptionHandler();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
if (origins is { Length: > 0 }) app.UseCors();

// Sirve el frontend compilado (wwwroot) y hace fallback a index.html para las rutas de la SPA.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<CambioPasswordPendienteMiddleware>();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();
app.Map("/api/{**resto}", () => Results.NotFound()); // /api desconocido => 404, no la SPA
app.MapFallbackToFile("index.html");

app.Run();

// Necesario para WebApplicationFactory en pruebas de integración.
public partial class Program;
