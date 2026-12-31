using ApiWeb.Contracts.Facturacion;
using BizFacturacion.Entities;

namespace ApiWeb.Presenters.Facturacion;

/// <summary>Traduce los catálogos de facturación al contrato JSON. Funciones puras que usan los controllers.</summary>
public static class FacturacionPresenter
{
    public static CondicionVentaDTO PresentCondicionVenta(CondicionVenta condicion) => new()
    {
        Id = condicion.Id,
        Codigo = condicion.Codigo,
        Descripcion = condicion.Descripcion,
        DescuentoPorcentaje = condicion.DescuentoPorcentaje,
        RequiereCuentaCorriente = condicion.RequiereCuentaCorriente,
        Activo = condicion.Activo,
        RowVersion = condicion.RowVersion
    };

    public static IReadOnlyList<CondicionVentaDTO> PresentCondicionesVenta(IReadOnlyList<CondicionVenta> condiciones) =>
        [.. condiciones.Select(PresentCondicionVenta)];

    public static IReadOnlyList<MedioPagoDTO> PresentMediosPago(IReadOnlyList<TipoMedioPago> mediosPago) =>
        [.. mediosPago.Select(m => new MedioPagoDTO
        {
            Id = m.Id,
            Codigo = m.Codigo,
            Descripcion = m.Descripcion,
            EsTarjeta = m.EsTarjeta,
            RequiereReferencia = m.RequiereReferencia
        })];

    public static MarcaTarjetaDTO PresentMarcaTarjeta(MarcaTarjeta marca) => new()
    {
        Id = marca.Id,
        Descripcion = marca.Descripcion,
        Activo = marca.Activo,
        RowVersion = marca.RowVersion
    };

    public static IReadOnlyList<MarcaTarjetaDTO> PresentMarcasTarjeta(IReadOnlyList<MarcaTarjeta> marcas) =>
        [.. marcas.Select(PresentMarcaTarjeta)];

    public static PlanFinanciacionDTO PresentPlanFinanciacion(PlanFinanciacion plan) => new()
    {
        Id = plan.Id,
        Descripcion = plan.Descripcion,
        MarcaTarjetaId = plan.MarcaTarjetaId,
        CantidadCuotas = plan.CantidadCuotas,
        Coeficiente = plan.Coeficiente,
        Activo = plan.Activo,
        RowVersion = plan.RowVersion
    };

    public static IReadOnlyList<PlanFinanciacionDTO> PresentPlanesFinanciacion(IReadOnlyList<PlanFinanciacion> planes) =>
        [.. planes.Select(PresentPlanFinanciacion)];
}
