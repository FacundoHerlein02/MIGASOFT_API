using BizCore.Results;
using BizSeguridad.QueryResults;

namespace BizSeguridad.Domain;

/// <summary>
/// Cálculo del permiso efectivo y validación de lo que se asigna. Es la única definición de "tener un permiso":
/// la usan el ABM, la regla del último administrador y, más adelante, la autorización de cada endpoint.
/// </summary>
public static class ReglasPermisos
{
    /// <summary>Permiso efectivo = el de sus grupos, salvo que una excepción individual diga otra cosa (el denegar gana).</summary>
    public static bool EsEfectivo(bool otorgadoPorGrupo, bool? excepcion) => excepcion ?? otorgadoPorGrupo;

    /// <summary>De dónde sale el permiso, o null si no lo tiene por ningún lado.</summary>
    public static string? Origen(bool otorgadoPorGrupo, bool? excepcion) => excepcion switch
    {
        false => OrigenesPermiso.Denegado,
        true => OrigenesPermiso.Permitido,
        null => otorgadoPorGrupo ? OrigenesPermiso.Grupo : null
    };

    /// <summary>Hay al menos un usuario con el permiso efectivo. Los accesos ya vienen solo de usuarios activos.</summary>
    public static bool AlguienLoTiene(IEnumerable<AccesoPermiso> accesos) =>
        accesos.Any(a => EsEfectivo(a.OtorgadoPorGrupo, a.Excepcion));

    /// <summary>Un grupo o un permiso cargado dos veces suele ser un error de carga: se rechaza en vez de ignorarlo.</summary>
    public static Result ValidarAsignaciones(IReadOnlyList<int> grupoIds, IReadOnlyList<ExcepcionPermiso> excepciones)
    {
        var notificacion = new Notificacion();
        foreach (var repetido in Repetidos(grupoIds))
            notificacion.Agregar(Errors.Seguridad.GrupoRepetido(repetido));
        foreach (var repetido in Repetidos(excepciones.Select(e => e.PermisoId)))
            notificacion.Agregar(Errors.Seguridad.PermisoRepetido(repetido));

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }

    /// <summary>Lo mismo para los permisos de un grupo.</summary>
    public static Result ValidarPermisos(IReadOnlyList<int> permisoIds)
    {
        var notificacion = new Notificacion();
        foreach (var repetido in Repetidos(permisoIds))
            notificacion.Agregar(Errors.Seguridad.PermisoRepetido(repetido));

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }

    /// <summary>Los grupos o las excepciones nuevas son distintos de los que tiene hoy (sin importar el orden).</summary>
    public static bool CambiaronAccesos(
        UsuarioDetalle actual, IReadOnlyList<int> grupoIds, IReadOnlyList<ExcepcionPermiso> excepciones) =>
        !actual.Grupos.Select(g => g.Id).ToHashSet().SetEquals(grupoIds)
        || !actual.Excepciones.Select(e => new ExcepcionPermiso(e.PermisoId, e.Permitido)).ToHashSet().SetEquals(excepciones);

    /// <summary>Estado de los accesos para el detalle de la bitácora, recortado al largo de la columna.</summary>
    public static string DescribirAccesos(UsuarioDetalle usuario)
    {
        static string Lista(IEnumerable<string> codigos) => codigos.Any() ? string.Join(", ", codigos.Order()) : "ninguno";

        var texto = $"Grupos: {Lista(usuario.Grupos.Select(g => g.Codigo))}. "
            + $"Permitidos: {Lista(usuario.Excepciones.Where(e => e.Permitido).Select(e => e.Codigo))}. "
            + $"Denegados: {Lista(usuario.Excepciones.Where(e => !e.Permitido).Select(e => e.Codigo))}.";
        return texto.Length <= LargoMaximoDetalle ? texto : texto[..(LargoMaximoDetalle - 3)] + "...";
    }

    /// <summary>Largo de UsuarioEventoSeguridad.Detalle.</summary>
    public const int LargoMaximoDetalle = 400;

    private static IEnumerable<int> Repetidos(IEnumerable<int> ids) =>
        ids.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => g.Key).Order();
}
