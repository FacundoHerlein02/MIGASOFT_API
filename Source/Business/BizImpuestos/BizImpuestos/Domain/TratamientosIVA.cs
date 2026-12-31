namespace BizImpuestos.Domain;

/// <summary>
/// Cómo trata el IVA a un artículo o a un renglón de comprobante. Gravado al 0 % no es lo mismo que exento: ARCA los pide
/// por separado.
/// </summary>
public static class TratamientosIVA
{
    public const string Gravado = "G";

    public const string Exento = "E";

    public const string NoGravado = "N";
}
