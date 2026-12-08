using BizCore.Results;

namespace BizSeguridad.Domain;

/// <summary>
/// Qué clave se acepta, con el criterio de NIST 800-63B: lo que la hace difícil de adivinar es el largo.
/// Sin reglas de combinación (terminan en "Panaderia1!") ni vencimiento periódico. Admite cualquier carácter.
/// </summary>
public static class PoliticaClave
{
    public const int LongitudMinima = 10;

    public const int LongitudMaxima = 128;

    public static Result Validar(string clave, string nombreUsuario)
    {
        var notificacion = new Notificacion();

        // Se cuentan caracteres Unicode, no unidades de UTF-16: un emoji es un carácter.
        var longitud = clave.EnumerateRunes().Count();
        if (longitud is < LongitudMinima or > LongitudMaxima)
            notificacion.Agregar(Errors.Seguridad.ClaveLongitud(LongitudMinima, LongitudMaxima));

        if (clave.Contains(nombreUsuario.Trim(), StringComparison.OrdinalIgnoreCase))
            notificacion.Agregar(Errors.Seguridad.ClaveContieneUsuario);

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }
}
