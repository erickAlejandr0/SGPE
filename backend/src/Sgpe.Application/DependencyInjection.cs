using Microsoft.Extensions.DependencyInjection;
using Sgpe.Application.Abstractions;
using Sgpe.Application.Services;

namespace Sgpe.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IAuditoria, AuditoriaService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPersonalService, PersonalService>();
        services.AddScoped<ICasoService, CasoService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IPacienteService, PacienteService>();
        services.AddScoped<ICitaService, CitaService>();
        services.AddScoped<IResumenService, ResumenService>();
        services.AddScoped<IExpedienteService, ExpedienteService>();
        return services;
    }
}
