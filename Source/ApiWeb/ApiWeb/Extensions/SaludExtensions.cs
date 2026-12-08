using DCCore.Persistence.Generated;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ApiWeb.Extensions;

/// <summary>
/// Health check para el monitoreo (IIS, un balanceador, una herramienta de uptime): <c>GET /health</c> responde sin
/// token 200 "Healthy" si la API llega a la base y 503 "Unhealthy" si no. No dice nada más: ni el error, ni el
/// servidor, ni la base. El detalle de la falla queda en el log.
/// </summary>
public static class SaludExtensions
{
    public const string Ruta = "/health";

    // Una base colgada no deja al monitor esperando: pasado este tiempo, la API está caída.
    private static readonly TimeSpan EsperaMaxima = TimeSpan.FromSeconds(5);

    public static IServiceCollection AddSalud(this IServiceCollection services)
    {
        services.AddHealthChecks().AddCheck<BaseDatosHealthCheck>("base-de-datos", timeout: EsperaMaxima);
        return services;
    }

    /// <summary>Anónimo (el monitor no tiene token) y solo GET.</summary>
    public static IEndpointConventionBuilder MapSalud(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapHealthChecks(Ruta).WithMetadata(new HttpMethodMetadata([HttpMethods.Get])).AllowAnonymous();

    private sealed class BaseDatosHealthCheck(AppDbContext db) : IHealthCheck
    {
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
            await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("No se puede conectar a la base.");
    }
}
