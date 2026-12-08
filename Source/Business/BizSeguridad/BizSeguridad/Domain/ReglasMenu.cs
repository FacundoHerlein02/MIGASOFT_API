using BizSeguridad.QueryResults;

namespace BizSeguridad.Domain;

/// <summary>
/// Qué parte del menú ve un usuario. Ocultar una opción es UX, no seguridad: la API controla el mismo permiso en cada acción.
/// </summary>
public static class ReglasMenu
{
    /// <summary>
    /// El árbol visible con estos permisos efectivos. Una opción con permiso se ve si el usuario lo tiene; una carpeta
    /// (sin permiso) se ve si le queda alguna hija visible. Lo que cuelga de una opción que no se ve (sin permiso, inactiva
    /// o dada de baja, es decir, ausente de <paramref name="opciones"/>) tampoco se ve. En cada nivel, por Orden y Codigo.
    /// </summary>
    public static IReadOnlyList<OpcionMenu> Visibles(IReadOnlyList<OpcionCatalogo> opciones, IReadOnlyCollection<string> permisos)
    {
        var hijas = opciones.Where(o => o.PadreId is not null).ToLookup(o => o.PadreId!.Value);
        var concedidos = permisos.ToHashSet(StringComparer.Ordinal);
        // Se arma desde las raíces: una opción cuyo padre no vino nunca se alcanza.
        return Nivel(opciones.Where(o => o.PadreId is null), hijas, concedidos);
    }

    private static List<OpcionMenu> Nivel(
        IEnumerable<OpcionCatalogo> nivel, ILookup<int, OpcionCatalogo> hijas, HashSet<string> permisos) =>
        [.. nivel.OrderBy(o => o.Orden).ThenBy(o => o.Codigo, StringComparer.Ordinal)
            .Select(o => Visible(o, hijas, permisos))
            .OfType<OpcionMenu>()];

    private static OpcionMenu? Visible(OpcionCatalogo opcion, ILookup<int, OpcionCatalogo> hijas, HashSet<string> permisos)
    {
        if (opcion.Permiso is not null && !permisos.Contains(opcion.Permiso))
            return null;

        var visibles = Nivel(hijas[opcion.Id], hijas, permisos);
        // Una carpeta sin nada visible adentro llevaría a ninguna pantalla.
        if (opcion.Permiso is null && visibles.Count == 0)
            return null;

        return new OpcionMenu(opcion.Codigo, opcion.Descripcion, opcion.Tooltip, opcion.Icono, visibles);
    }
}
