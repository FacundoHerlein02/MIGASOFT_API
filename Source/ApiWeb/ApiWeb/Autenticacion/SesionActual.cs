using BizCore.Results;
using BizSeguridad.QueryResults;

namespace ApiWeb.Autenticacion;

/// <summary>
/// La sesión del request, tal como la leyó la validación del token (una vez por request). Scoped: cada request tiene la suya.
/// </summary>
public sealed class SesionActual
{
    public SesionVigente? Sesion { get; set; }

    /// <summary>
    /// Quien opera: el autor que queda en la auditoría. Solo en acciones que exigen token, donde la autorización ya
    /// garantizó la sesión; sin ella es un error de programación, no del cliente.
    /// </summary>
    public int UsuarioId => Sesion?.UsuarioId
        ?? throw new InvalidOperationException("No hay sesión: la acción tiene que exigir token para saber quién opera.");

    public Result<SesionVigente> Obtener() =>
        Sesion is null ? Result<SesionVigente>.Failure(Errors.Seguridad.SesionInvalida) : Result<SesionVigente>.Success(Sesion);
}
