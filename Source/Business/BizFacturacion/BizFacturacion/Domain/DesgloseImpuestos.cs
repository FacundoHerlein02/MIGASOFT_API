using BizFacturacion.QueryResults;
using BizImpuestos.Domain;

namespace BizFacturacion.Domain;

/// <summary>IVA de una alícuota: sobre qué base y cuánto.</summary>
public sealed record IvaPorAlicuota(decimal Alicuota, decimal BaseImponible, decimal Importe);

/// <summary>Un tipo de tributo con su total y lo que aporta cada provincia.</summary>
public sealed record TributoPorTipo(string Tipo, decimal Total, IReadOnlyList<TributoComprobante> Jurisdicciones);

/// <summary>Cómo se muestran los impuestos de un comprobante. El IVA sale de los renglones: no se guarda totalizado.</summary>
public static class DesgloseImpuestos
{
    /// <summary>Solo lo gravado: lo exento y lo no gravado no llevan IVA y tienen su propio total.</summary>
    public static IReadOnlyList<IvaPorAlicuota> Iva(IReadOnlyList<RenglonComprobante> renglones) =>
        [.. renglones
            .Where(r => r.TratamientoIVA == TratamientosIVA.Gravado)
            .GroupBy(r => r.AlicuotaIVA)
            .OrderBy(g => g.Key)
            .Select(g => new IvaPorAlicuota(g.Key, g.Sum(r => r.Neto), g.Sum(r => r.IVA)))];

    public static IReadOnlyList<TributoPorTipo> Tributos(IReadOnlyList<TributoComprobante> tributos) =>
        [.. tributos.GroupBy(t => t.Tipo).Select(g => new TributoPorTipo(g.Key, g.Sum(t => t.Importe), [.. g]))];
}
