namespace BizSeguridad.Domain;

/// <summary>De dónde sale un permiso de un usuario, para mostrarlo en la pantalla de accesos.</summary>
public static class OrigenesPermiso
{
    /// <summary>Lo otorga alguno de sus grupos.</summary>
    public const string Grupo = "GRUPO";

    /// <summary>Se le permite a él, aunque ningún grupo se lo dé.</summary>
    public const string Permitido = "PERMITIDO";

    /// <summary>Se le deniega a él, aunque un grupo se lo dé.</summary>
    public const string Denegado = "DENEGADO";
}
