using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ApiWeb.Extensions;

/// <summary>
/// El botón Authorize de Swagger (solo en Development): se pega el token del login y la interfaz lo manda en cada pedido.
/// Solo documenta: quien exige el token es la política de autorización, no Swagger.
/// </summary>
public static class SwaggerExtensions
{
    private const string Esquema = "Bearer";

    /// <summary>Declara el token Bearer como requisito de toda la API, menos en las acciones anónimas.</summary>
    public static void AddTokenBearer(this SwaggerGenOptions options)
    {
        options.AddSecurityDefinition(Esquema, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "El accessToken que devuelve POST MIGASOFT/sesiones, sin la palabra Bearer.",
        });
        options.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(Esquema, documento)] = [],
        });
        options.OperationFilter<SinTokenEnAnonimas>();
    }

    // El login y la renovación no llevan token: un security vacío anula el requisito global en esa operación.
    private sealed class SinTokenEnAnonimas : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (context.ApiDescription.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
                operation.Security = [];
        }
    }
}
