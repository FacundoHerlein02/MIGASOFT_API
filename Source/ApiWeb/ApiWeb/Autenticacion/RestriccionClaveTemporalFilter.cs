using ApiWeb.Extensions;
using BizCore.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ApiWeb.Autenticacion;

/// <summary>
/// Filtro global: con una clave temporal (DebeCambiarClave) el token solo sirve para las acciones marcadas con
/// [PermitidoConClaveTemporal]. Así quien recibió la temporal por mensaje tiene que poner una propia antes de trabajar.
/// Las acciones anónimas (login, renovación) no se restringen.
/// </summary>
public sealed class RestriccionClaveTemporalFilter(SesionActual sesionActual) : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (sesionActual.Sesion is not { DebeCambiarClave: true })
            return;

        var metadata = context.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<PermitidoConClaveTemporalAttribute>().Any() || metadata.OfType<IAllowAnonymous>().Any())
            return;

        context.Result = Result.Failure(Errors.Seguridad.DebeCambiarClave).ToActionResult();
    }
}
