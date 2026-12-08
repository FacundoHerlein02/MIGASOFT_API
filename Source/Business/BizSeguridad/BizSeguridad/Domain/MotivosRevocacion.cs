namespace BizSeguridad.Domain;

/// <summary>Valores de UsuarioSesion.MotivoRevocacion. Son los del CHECK de la tabla.</summary>
public static class MotivosRevocacion
{
    /// <summary>El usuario cerró la sesión.</summary>
    public const string Logout = "LOGOUT";

    /// <summary>Llegó un refresh token ya usado: se revoca la familia entera.</summary>
    public const string Reuso = "REUSO";

    /// <summary>Cambio de clave, reseteo, baja, desactivación o cierre de todas las sesiones.</summary>
    public const string Seguridad = "SEGURIDAD";
}
