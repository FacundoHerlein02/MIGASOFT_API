using ApiWeb.Extensions;
using BizCore.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ApiWeb.Autenticacion;

/// <summary>
/// La acción exige token (como [Authorize]) y además el permiso: sin él responde 403 SEG_SIN_PERMISO. El permiso sale
/// de SesionActual, que se lee de la base en cada request: quitarle el permiso a alguien corta el acceso al instante.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequierePermisoAttribute(string permiso) : AuthorizeAttribute, IAuthorizationFilter
{
    public string Permiso { get; } = permiso;

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        // Sin sesión no se llega acá ([Authorize] responde 401 antes); si pasara, se rechaza igual.
        var sesion = context.HttpContext.RequestServices.GetRequiredService<SesionActual>().Sesion;
        if (sesion is null)
            context.Result = Result.Failure(Errors.Seguridad.SesionInvalida).ToActionResult();
        else if (!sesion.Permisos.Contains(Permiso))
            context.Result = Result.Failure(Errors.Seguridad.SinPermiso).ToActionResult();
    }
}
