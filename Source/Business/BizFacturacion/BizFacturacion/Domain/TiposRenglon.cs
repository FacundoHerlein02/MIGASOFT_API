namespace BizFacturacion.Domain;

/// <summary>
/// Qué es cada renglón (ComprobanteDetalle.TipoRenglon). Nunca se deduce de la descripción. La base admite también 'C', otro
/// concepto, que van a usar las notas de crédito y débito.
/// </summary>
public static class TiposRenglon
{
    public const string Articulo = "A";

    /// <summary>Interés por financiar la venta, con tarjeta o en cuenta corriente.</summary>
    public const string Interes = "I";
}
