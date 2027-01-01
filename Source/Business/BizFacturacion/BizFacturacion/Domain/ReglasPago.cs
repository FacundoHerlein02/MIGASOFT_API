using BizCore.Results;
using BizFacturacion.Commands;
using BizFacturacion.Entities;

namespace BizFacturacion.Domain;

/// <summary>Un pago con su medio y su plan ya leídos. Plan null = un pago.</summary>
public sealed record PagoResuelto(PagoVenta Pago, TipoMedioPago Medio, PlanFinanciacion? Plan)
{
    /// <summary>Lo que se agrega al importe por financiarlo, con IVA incluido.</summary>
    public decimal Interes => ReglasPago.Interes(Pago.Importe, Plan?.Coeficiente);

    /// <summary>En más de una cuota o con interés.</summary>
    public bool Financiado => Plan is { } plan && (plan.CantidadCuotas > 1 || plan.Coeficiente > 1);
}

/// <summary>Con qué se puede pagar cada venta.</summary>
public static class ReglasPago
{
    /// <summary>Lo que agrega un plan al importe financiado. Coeficiente null = sin plan.</summary>
    public static decimal Interes(decimal importe, decimal? coeficiente) =>
        Math.Round(importe * ((coeficiente ?? 1) - 1), 2, MidpointRounding.AwayFromZero);

    /// <summary>Cada pago trae lo que pide su medio, y juntos corresponden a la condición de venta.</summary>
    public static Result Validar(string codigoCondicion, IReadOnlyList<PagoResuelto> pagos)
    {
        var notificacion = new Notificacion();

        foreach (var pago in pagos)
            ValidarPago(pago, notificacion);

        if (codigoCondicion == CodigosCondicionVenta.Contado && pagos.Any(p => p.Financiado))
            notificacion.Agregar(Errors.Facturacion.ContadoFinanciado);

        if (codigoCondicion == CodigosCondicionVenta.Tarjeta && pagos.All(p => p.Plan is null))
            notificacion.Agregar(Errors.Facturacion.TarjetaSinPlan);

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }

    /// <summary>
    /// Los pagos más lo financiado en cuenta corriente cubren la venta justa. Si no, también puede ser que un precio haya
    /// cambiado mientras se cargaba.
    /// </summary>
    public static Result ValidarImporte(IReadOnlyList<PagoVenta> pagos, decimal financiado, decimal totalVenta)
    {
        var cargado = pagos.Sum(p => p.Importe) + financiado;
        return cargado == totalVenta ? Result.Success() : Result.Failure(Errors.Facturacion.PagosNoCoinciden(cargado, totalVenta));
    }

    private static void ValidarPago(PagoResuelto resuelto, Notificacion notificacion)
    {
        var (pago, medio, plan) = resuelto;

        // Un cheque hay que registrarlo en Tesorería, que todavía no existe: sin eso se perdería el rastro del papel.
        if (medio.Codigo == CodigosTipoMedioPago.Cheque)
        {
            notificacion.Agregar(Errors.Facturacion.ChequeNoDisponible);
            return;
        }

        if (medio.RequiereReferencia && pago.NumeroReferencia is null)
            notificacion.Agregar(Errors.Facturacion.PagoSinReferencia(medio.Descripcion));

        if (!medio.EsTarjeta)
        {
            if (pago.MarcaTarjetaId is not null || pago.PlanFinanciacionId is not null)
                notificacion.Agregar(Errors.Facturacion.PagoNoEsTarjeta(medio.Descripcion));
            return;
        }

        if (pago.MarcaTarjetaId is null)
            notificacion.Agregar(Errors.Facturacion.PagoSinMarca(medio.Descripcion));

        if (plan is null)
            return;

        if (medio.Codigo == CodigosTipoMedioPago.TarjetaDebito)
            notificacion.Agregar(Errors.Facturacion.DebitoConPlan);
        else if (pago.MarcaTarjetaId is not null && plan.MarcaTarjetaId != pago.MarcaTarjetaId)
            notificacion.Agregar(Errors.Facturacion.PlanDeOtraMarca);
    }
}
