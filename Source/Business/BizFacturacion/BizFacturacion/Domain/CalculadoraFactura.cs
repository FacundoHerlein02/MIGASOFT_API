using BizCore.Results;
using BizImpuestos.Domain;

namespace BizFacturacion.Domain;

/// <summary>Un artículo a facturar. El precio va sin IVA; AlicuotaIVA y DescuentoPorcentaje son porcentajes.</summary>
public sealed record RenglonVenta(
    decimal Cantidad, decimal PrecioUnitario, decimal DescuentoPorcentaje, string TratamientoIVA, int AlicuotaIVAId, decimal AlicuotaIVA);

/// <summary>Un renglón con sus importes: Neto es el bruto menos el descuento, sin IVA.</summary>
public sealed record RenglonCalculado(
    decimal Cantidad, decimal PrecioUnitario, decimal Descuento, string TratamientoIVA, int AlicuotaIVAId, decimal AlicuotaIVA,
    decimal Neto, decimal IVA)
{
    public decimal Total => Neto + IVA;
}

/// <summary>Importes de la cabecera, separados como los pide ARCA.</summary>
public sealed record TotalesFactura(
    decimal SubTotal, decimal Descuento, decimal NetoGravado, decimal NoGravado, decimal Exento, decimal IVA)
{
    public decimal Total => NetoGravado + NoGravado + Exento + IVA;
}

/// <summary>
/// Importes de una factura, como funciones puras. El IVA se calcula sobre el total de cada alícuota y los centavos se
/// reparten entre sus renglones: así la suma de los renglones coincide siempre con lo que se informa a ARCA.
/// </summary>
public static class CalculadoraFactura
{
    /// <summary>Tope de una venta. Frena un error de tipeo y asegura que ningún importe desborde las columnas de la base.</summary>
    public const decimal ImporteMaximo = 999_999_999_999.99m;

    private const decimal Centavo = 0.01m;

    /// <summary>
    /// Renglones de artículos. El descuento del renglón y el de la condición de venta se aplican uno después del otro.
    /// </summary>
    public static Result<IReadOnlyList<RenglonCalculado>> CalcularArticulos(
        IReadOnlyList<RenglonVenta> renglones, decimal descuentoCondicion)
    {
        var sinIva = renglones.Select(r =>
        {
            var bruto = Redondear(r.Cantidad * r.PrecioUnitario);
            var neto = Redondear(bruto * (1 - r.DescuentoPorcentaje / 100) * (1 - descuentoCondicion / 100));
            return new RenglonCalculado(
                r.Cantidad, r.PrecioUnitario, bruto - neto, r.TratamientoIVA, r.AlicuotaIVAId, r.AlicuotaIVA, neto, IVA: 0);
        }).ToArray();

        // Antes de repartir el IVA: con importes desmedidos, la cuenta se pasaría de lo que admite un decimal.
        if (sinIva.Sum(r => r.Neto + r.Descuento) > ImporteMaximo)
            return Result<IReadOnlyList<RenglonCalculado>>.Failure(Errors.Facturacion.ImporteExcesivo);

        foreach (var indices in Enumerable.Range(0, sinIva.Length).GroupBy(i => Clave(sinIva[i])))
        {
            int[] grupo = [.. indices];
            decimal[] netos = [.. grupo.Select(i => sinIva[i].Neto)];
            var iva = Repartir(Redondear(netos.Sum() * indices.Key.AlicuotaIVA / 100), netos);

            for (var i = 0; i < grupo.Length; i++)
                sinIva[grupo[i]] = sinIva[grupo[i]] with { IVA = iva[i] };
        }

        return Result<IReadOnlyList<RenglonCalculado>>.Success(sinIva);
    }

    /// <summary>
    /// Los renglones de concepto de cada interés, en el mismo orden. El interés ya incluye su IVA y sigue el tratamiento de
    /// lo que se financia: si la venta mezcla alícuotas, se reparte entre ellas según lo que pesa cada una.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<RenglonCalculado>> CalcularIntereses(
        IReadOnlyList<RenglonCalculado> articulos, IReadOnlyList<decimal> intereses)
    {
        var grupos = articulos.GroupBy(Clave)
            .Select(g => new { g.Key, Peso = g.Sum(r => r.Total) })
            .ToArray();
        decimal[] pesos = [.. grupos.Select(g => g.Peso)];
        decimal[] netos = [.. articulos.GroupBy(Clave).Select(g => g.Sum(r => r.Neto))];
        decimal[] totales = [.. pesos];

        var resultado = new List<IReadOnlyList<RenglonCalculado>>();
        foreach (var interes in intereses)
        {
            var partes = Repartir(interes, pesos);
            var renglones = new List<RenglonCalculado>();

            for (var i = 0; i < grupos.Length; i++)
            {
                if (partes[i] == 0)
                    continue;

                // El neto sale del total acumulado de la alícuota, no del interés suelto: si no, el redondeo de cada renglón
                // alejaría el IVA del que da el neto total, que es el que controla ARCA.
                totales[i] += partes[i];
                var neto = Redondear(totales[i] / (1 + grupos[i].Key.AlicuotaIVA / 100)) - netos[i];
                netos[i] += neto;

                renglones.Add(new RenglonCalculado(Cantidad: 1, PrecioUnitario: neto, Descuento: 0,
                    grupos[i].Key.TratamientoIVA, grupos[i].Key.AlicuotaIVAId, grupos[i].Key.AlicuotaIVA, neto, partes[i] - neto));
            }

            resultado.Add(renglones);
        }

        return resultado;
    }

    public static TotalesFactura Totalizar(IReadOnlyCollection<RenglonCalculado> renglones) => new(
        SubTotal: renglones.Sum(r => r.Neto + r.Descuento),
        Descuento: renglones.Sum(r => r.Descuento),
        NetoGravado: SumarNeto(renglones, TratamientosIVA.Gravado),
        NoGravado: SumarNeto(renglones, TratamientosIVA.NoGravado),
        Exento: SumarNeto(renglones, TratamientosIVA.Exento),
        IVA: renglones.Sum(r => r.IVA));

    /// <summary>
    /// Reparte un importe en proporción a los pesos, sin perder ni sumar centavos: los que sobran van a las partes que
    /// más perdieron al redondear.
    /// </summary>
    private static decimal[] Repartir(decimal importe, decimal[] pesos)
    {
        var total = pesos.Sum();
        if (total == 0)
            return new decimal[pesos.Length];

        decimal[] exactas = [.. pesos.Select(p => importe * p / total)];
        decimal[] partes = [.. exactas.Select(e => Math.Floor(e / Centavo) * Centavo)];
        var sobrantes = (int)((importe - partes.Sum()) / Centavo);

        foreach (var i in Enumerable.Range(0, pesos.Length).OrderByDescending(i => exactas[i] - partes[i]).Take(sobrantes))
            partes[i] += Centavo;

        return partes;
    }

    private static decimal SumarNeto(IEnumerable<RenglonCalculado> renglones, string tratamiento) =>
        renglones.Where(r => r.TratamientoIVA == tratamiento).Sum(r => r.Neto);

    private static (string TratamientoIVA, int AlicuotaIVAId, decimal AlicuotaIVA) Clave(RenglonCalculado r) =>
        (r.TratamientoIVA, r.AlicuotaIVAId, r.AlicuotaIVA);

    private static decimal Redondear(decimal importe) => Math.Round(importe, 2, MidpointRounding.AwayFromZero);
}
