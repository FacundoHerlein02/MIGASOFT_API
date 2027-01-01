using ApiWeb.Contracts.Comun;
using ApiWeb.Contracts.Facturacion;
using ApiWeb.Presenters.Comun;
using BizCore.Paginacion;
using BizFacturacion.Domain;
using BizFacturacion.QueryResults;

namespace ApiWeb.Presenters.Facturacion;

/// <summary>Traduce los comprobantes al contrato JSON, con los impuestos ya agrupados.</summary>
public static class ComprobantePresenter
{
    public static ComprobanteDTO Present(ComprobanteConsultado comprobante)
    {
        var cabecera = comprobante.Cabecera;

        return new ComprobanteDTO
        {
            Id = cabecera.Id,
            TipoCodigo = cabecera.TipoCodigo,
            TipoDescripcion = cabecera.TipoDescripcion,
            Letra = cabecera.Letra,
            PuntoVenta = cabecera.PuntoVenta,
            Numero = cabecera.Numero,
            Fecha = cabecera.Fecha,
            SucursalId = cabecera.SucursalId,
            Sucursal = cabecera.Sucursal,
            ClienteId = cabecera.ClienteId,
            Cliente = cabecera.Cliente,
            Receptor = cabecera.ReceptorDocTipo is { } docTipo
                ? new ReceptorDTO
                {
                    DocTipo = docTipo,
                    DocNro = cabecera.ReceptorDocNro,
                    Nombre = cabecera.ReceptorNombre,
                    CategoriaIVA = cabecera.ReceptorCategoriaIVA
                }
                : null,
            CondicionVentaId = cabecera.CondicionVentaId,
            CondicionVenta = cabecera.CondicionVenta,
            Moneda = cabecera.Moneda,
            Cotizacion = cabecera.Cotizacion,
            Observaciones = cabecera.Observaciones,
            DocumentoOrigenId = cabecera.DocumentoOrigenId,
            Renglones = [.. comprobante.Renglones.Select(PresentRenglon)],
            Pagos = [.. comprobante.Pagos.Select(PresentPago)],
            CuentaCorriente = PresentCuentaCorriente(cabecera, comprobante.Cuotas),
            SubTotal = cabecera.SubTotal,
            Descuento = cabecera.Descuento,
            NetoGravado = cabecera.NetoGravado,
            NoGravado = cabecera.NoGravado,
            Exento = cabecera.Exento,
            Iva = new IvaComprobanteDTO
            {
                Total = cabecera.IVA,
                Detalle = [.. DesgloseImpuestos.Iva(comprobante.Renglones)
                    .Select(i => new IvaAlicuotaDTO { Alicuota = i.Alicuota, Base = i.BaseImponible, Importe = i.Importe })]
            },
            Tributos = new TributosComprobanteDTO
            {
                Total = cabecera.OtrosTributos,
                Detalle = [.. DesgloseImpuestos.Tributos(comprobante.Tributos).Select(PresentTributo)]
            },
            Total = cabecera.Total
        };
    }

    public static PaginaDTO<ComprobanteResumenDTO> PresentPagina(Pagina<ComprobanteResumen> pagina) =>
        PaginaPresenter.Present(pagina, c => new ComprobanteResumenDTO
        {
            Id = c.Id,
            TipoCodigo = c.TipoCodigo,
            Letra = c.Letra,
            PuntoVenta = c.PuntoVenta,
            Numero = c.Numero,
            Fecha = c.Fecha,
            ClienteId = c.ClienteId,
            Cliente = c.Cliente,
            ReceptorNombre = c.ReceptorNombre,
            CondicionVenta = c.CondicionVenta,
            Iva = c.IVA,
            OtrosTributos = c.OtrosTributos,
            Total = c.Total
        });

    private static RenglonComprobanteDTO PresentRenglon(RenglonComprobante r) => new()
    {
        Orden = r.Orden,
        Tipo = r.TipoRenglon,
        ArticuloId = r.ArticuloId,
        ArticuloCodigo = r.ArticuloCodigo,
        Descripcion = r.Descripcion,
        Unidad = r.UnidadSimbolo,
        Cantidad = r.Cantidad,
        PrecioUnitario = r.PrecioUnitario,
        Descuento = r.Descuento,
        TratamientoIVA = r.TratamientoIVA,
        AlicuotaIVA = r.AlicuotaIVA,
        Neto = r.Neto,
        Iva = r.IVA
    };

    private static CuentaCorrienteComprobanteDTO? PresentCuentaCorriente(CabeceraComprobante cabecera, IReadOnlyList<CuotaComprobante> cuotas) =>
        cabecera.CuentaCorrienteId is { } cuentaId
            ? new CuentaCorrienteComprobanteDTO
            {
                CuentaCorrienteId = cuentaId,
                Titular = cabecera.Titular,
                Plan = cabecera.PlanPropio,
                Total = cuotas.Sum(c => c.Importe),
                Cuotas = [.. cuotas.Select(c => new CuotaComprobanteDTO
                {
                    Numero = c.Numero, FechaVencimiento = c.FechaVencimiento, Importe = c.Importe
                })]
            }
            : null;

    private static PagoComprobanteDTO PresentPago(PagoComprobante p) => new()
    {
        TipoMedioPagoId = p.TipoMedioPagoId,
        MedioPago = p.MedioPago,
        Importe = p.Importe,
        MarcaTarjeta = p.MarcaTarjeta,
        Plan = p.Plan,
        CantidadCuotas = p.CantidadCuotas,
        NumeroReferencia = p.NumeroReferencia
    };

    private static TributoTipoDTO PresentTributo(TributoPorTipo t) => new()
    {
        Tipo = t.Tipo,
        Total = t.Total,
        Jurisdicciones = [.. t.Jurisdicciones.Select(j => new TributoJurisdiccionDTO
        {
            Provincia = j.Provincia,
            Base = j.BaseImponible,
            Alicuota = j.Alicuota,
            Importe = j.Importe
        })]
    };
}
