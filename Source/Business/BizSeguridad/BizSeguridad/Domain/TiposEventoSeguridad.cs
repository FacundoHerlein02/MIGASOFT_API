namespace BizSeguridad.Domain;

/// <summary>Tipos de UsuarioEventoSeguridad que registra la administración de usuarios. Son los del CHECK de la tabla.</summary>
public static class TiposEventoSeguridad
{
    public const string Alta = "ALTA";
    public const string Baja = "BAJA";
    public const string Activacion = "ACTIVACION";
    public const string Desactivacion = "DESACTIVACION";
    public const string AccesosModificados = "ACCESOS_MODIFICADOS";
    public const string NombreUsuarioModificado = "NOMBRE_USUARIO_MODIFICADO";
}
