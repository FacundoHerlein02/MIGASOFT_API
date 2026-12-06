namespace BizSeguridad.Domain;

/// <summary>Códigos de los permisos que usa el código. Deben existir en la semilla de DataBase/Tablas/Permiso.sql.</summary>
public static class CodigosPermiso
{
    /// <summary>Administrar usuarios, grupos y permisos. Quien lo tiene efectivo es administrador.</summary>
    public const string UsuariosAdministrar = "USUARIOS_ADMINISTRAR";
}
