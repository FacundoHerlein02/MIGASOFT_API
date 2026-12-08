namespace BizCore.Results;

/// <summary>Define el status HTTP del error (lo traduce ResultExtensions.ToActionResult).</summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Business,
    Unexpected,

    /// <summary>401: credenciales incorrectas, usuario bloqueado o token inválido.</summary>
    Unauthorized,

    /// <summary>429: superó el límite de pedidos (p. ej. intentos de login por IP).</summary>
    TooManyRequests,

    /// <summary>403: el token es válido pero no alcanza (falta un permiso, o tiene que cambiar la clave temporal).</summary>
    Forbidden,

    /// <summary>413: el body del request supera el tamaño permitido.</summary>
    PayloadTooLarge,

    /// <summary>504: el request superó el tiempo máximo de procesamiento.</summary>
    Timeout,
}
