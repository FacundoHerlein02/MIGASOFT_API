using BizFacturacion.Commands;
using BizFacturacion.Entities;

namespace BizFacturacion.Domain;

/// <summary>Lo que se financia en la cuenta corriente, con su plan ya leído.</summary>
public sealed record FinanciacionPropia(VentaCuentaCorriente Pedido, PlanFinanciacion Plan)
{
    /// <summary>Lo que agrega el plan, con IVA incluido.</summary>
    public decimal Interes => ReglasPago.Interes(Pedido.Importe, Plan.Coeficiente);

    /// <summary>Lo que se va a deber: lo financiado más su interés.</summary>
    public decimal Deuda => Pedido.Importe + Interes;
}
