using BizCore.Results;

namespace BizCuentasCorrientes.Domain;

/// <summary>Una cuota de una venta financiada.</summary>
public sealed record Cuota(short Numero, DateOnly FechaVencimiento, decimal Importe);

/// <summary>Cómo se reparte una deuda en cuotas.</summary>
public static class CalendarioCuotas
{
    private const decimal Centavo = 0.01m;

    /// <summary>
    /// Cuotas iguales, con los centavos que sobran en la última. Cada vencimiento se cuenta desde la fecha de la venta y no
    /// desde la cuota anterior: así, una venta del 31 vence el último día de los meses cortos y vuelve al 31 en los largos.
    /// </summary>
    public static Result<IReadOnlyList<Cuota>> Armar(
        decimal importe, short cantidad, DateOnly fechaVenta, short mesesPrimerVencimiento, short mesesEntreVencimientos)
    {
        var importeCuota = Math.Floor(importe / cantidad / Centavo) * Centavo;
        if (importeCuota < Centavo)
            return Result<IReadOnlyList<Cuota>>.Failure(Errors.CuentasCorrientes.CuotasExcesivas(cantidad));

        return Result<IReadOnlyList<Cuota>>.Success([.. Enumerable.Range(1, cantidad).Select(numero => new Cuota(
            (short)numero,
            fechaVenta.AddMonths(mesesPrimerVencimiento + (numero - 1) * mesesEntreVencimientos),
            numero < cantidad ? importeCuota : importe - importeCuota * (cantidad - 1)))]);
    }
}
