namespace BizSeguridad.Domain;

/// <summary>Tipos de UsuarioEventoSeguridad que registran el ingreso y la administración de usuarios. Son los del CHECK de la tabla.</summary>
public static class TiposEventoSeguridad
{
    public const string LoginOk = "LOGIN_OK";
    public const string LoginFallido = "LOGIN_FALLIDO";

    /// <summary>No se dejó ingresar a un usuario existente: bloqueado, o inactivo con la clave correcta.</summary>
    public const string LoginRechazado = "LOGIN_RECHAZADO";

    public const string Bloqueo = "BLOQUEO";
    public const string Logout = "LOGOUT";

    /// <summary>Llegó un refresh token ya usado: se revocó la sesión entera.</summary>
    public const string ReusoToken = "REUSO_TOKEN";

    /// <summary>La cambió el propio usuario.</summary>
    public const string CambioClave = "CAMBIO_CLAVE";

    /// <summary>Se la reseteó un administrador.</summary>
    public const string ReseteoClave = "RESETEO_CLAVE";

    /// <summary>Un administrador le cerró todas las sesiones.</summary>
    public const string CierreSesiones = "CIERRE_SESIONES";


    public const string Alta = "ALTA";
    public const string Baja = "BAJA";
    public const string Activacion = "ACTIVACION";
    public const string Desactivacion = "DESACTIVACION";
    public const string AccesosModificados = "ACCESOS_MODIFICADOS";
    public const string NombreUsuarioModificado = "NOMBRE_USUARIO_MODIFICADO";
}
