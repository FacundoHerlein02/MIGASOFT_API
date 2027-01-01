using BizCore.Results;
using BizDocumentos.Domain;
using BizFacturacion.Commands;
using BizFacturacion.QueryResults;

namespace BizFacturacion.Domain;

/// <summary>Reglas de la factura que no necesitan la base: letra, receptor y si un pedido repetido es la misma venta.</summary>
public static class ReglasFactura
{
    /// <summary>Por ahora se factura solo en pesos: falta definir de dónde sale la cotización.</summary>
    public const string CodigoMoneda = "ARS";

    // Códigos de documento de ARCA (WSFEv1, DocTipo).
    private const short DocTipoCuit = 80;
    private const short DocTipoDni = 96;
    private const short DocTipoSinIdentificar = 99;
    private const string DocNroSinIdentificar = "0";

    /// <summary>
    /// Código del tipo de factura para una letra. Cuál le toca a cada cliente lo dice su categoría de IVA
    /// (CategoriaIVA.LetraFactura). null = letra que la empresa no emite.
    /// </summary>
    public static string? TipoFactura(string letra) => letra switch
    {
        "A" => CodigosTipoComprobante.FacturaA,
        "B" => CodigosTipoComprobante.FacturaB,
        _ => null
    };

    /// <summary>
    /// A nombre de quién sale la factura. El cliente consumidor final va sin identificar (ARCA rechaza su CUIT, que es el
    /// de la empresa) o con el nombre y DNI cargados, que son obligatorios desde el importe configurado.
    /// </summary>
    public static Result<Receptor> ResolverReceptor(
        ClienteVenta cliente, DatosReceptor? datos, decimal total, ParametrosFacturacion parametros)
    {
        if (!cliente.EsConsumidorFinal)
            return datos is null
                ? Result<Receptor>.Success(new Receptor(DocTipoCuit, cliente.CUIT, cliente.RazonSocial))
                : Result<Receptor>.Failure(Errors.Facturacion.ReceptorNoCorresponde);

        if (datos is not null)
            return Result<Receptor>.Success(new Receptor(DocTipoDni, datos.Dni, datos.Nombre.Trim()));

        return total >= parametros.ImporteReceptorObligatorio
            ? Result<Receptor>.Failure(Errors.Facturacion.ReceptorRequerido(parametros.ImporteReceptorObligatorio))
            : Result<Receptor>.Success(new Receptor(DocTipoSinIdentificar, DocNroSinIdentificar, cliente.RazonSocial));
    }

    /// <summary>
    /// true si el pedido es la venta ya emitida con esa clave. Compara lo que mandó quien vende, nunca los precios de hoy: si
    /// cambió la lista entre los dos pedidos, sigue siendo la misma venta. Un descuento o una lista distintos se notan en
    /// el importe de los pagos.
    /// </summary>
    public static bool EsLaMisma(FacturaEmitida emitida, AltaFacturaCommand pedido) =>
        emitida.UserId == pedido.UserId
        && emitida.SucursalId == pedido.SucursalId
        && MismoCliente(emitida, pedido.ClienteId)
        && emitida.CondicionVentaId == pedido.CondicionVentaId
        && MismoReceptor(emitida.Receptor, pedido.Receptor)
        && MismasLineas(emitida.Lineas, pedido.Lineas)
        && MismosPagos(emitida.Pagos, pedido.Pagos)
        && MismaFinanciacion(emitida.Deuda, pedido.CuentaCorriente);

    // Sin cliente en el pedido fue al consumidor final de la sucursal, que pudo cambiar: alcanza con que la factura sea a uno.
    private static bool MismoCliente(FacturaEmitida emitida, int? pedido) =>
        pedido is { } clienteId ? emitida.ClienteId == clienteId : emitida.Receptor.DocTipo != DocTipoCuit;

    // Solo los datos cargados en la venta dejan un receptor con DNI.
    private static bool MismoReceptor(Receptor emitido, DatosReceptor? pedido) =>
        pedido is null
            ? emitido.DocTipo != DocTipoDni
            : emitido == new Receptor(DocTipoDni, pedido.Dni, pedido.Nombre.Trim());

    // Sin precio en el pedido se usó el de la lista, que pudo cambiar: no se compara.
    private static bool MismasLineas(IReadOnlyList<LineaEmitida> emitidas, IReadOnlyList<LineaVenta> pedidas) =>
        emitidas.SequenceEqual(pedidas.Select((l, i) => new LineaEmitida(l.ArticuloId, l.Cantidad,
            l.PrecioUnitario ?? emitidas.ElementAtOrDefault(i)?.PrecioUnitario ?? 0)));

    // Sin mirar el orden: los pagos no guardan en qué orden se cargaron. El pedido trae el importe sin interés: se le suma.
    private static bool MismosPagos(IReadOnlyList<PagoEmitido> emitidos, IReadOnlyList<PagoVenta> pedidos)
    {
        var coeficientes = emitidos.Where(p => p.PlanFinanciacionId is not null)
            .DistinctBy(p => p.PlanFinanciacionId)
            .ToDictionary(p => p.PlanFinanciacionId!.Value, p => p.Coeficiente);

        return Ordenar(emitidos).SequenceEqual(Ordenar(pedidos.Select(p =>
        {
            var coeficiente = p.PlanFinanciacionId is { } plan ? coeficientes.GetValueOrDefault(plan) : null;
            return new PagoEmitido(p.TipoMedioPagoId, p.MarcaTarjetaId, p.PlanFinanciacionId, p.NumeroReferencia,
                p.Importe + ReglasPago.Interes(p.Importe, coeficiente), coeficiente);
        })));
    }

    // Igual que los pagos: el pedido trae lo financiado sin interés.
    private static bool MismaFinanciacion(DeudaEmitida? emitida, VentaCuentaCorriente? pedida) =>
        emitida is null || pedida is null
            ? emitida is null && pedida is null
            : emitida.CuentaCorrienteId == pedida.CuentaCorrienteId
              && emitida.CantidadCuotas == pedida.CantidadCuotas
              && emitida.Importe == pedida.Importe + ReglasPago.Interes(pedida.Importe, emitida.Coeficiente);

    private static IEnumerable<PagoEmitido> Ordenar(IEnumerable<PagoEmitido> pagos) =>
        pagos.OrderBy(p => (p.TipoMedioPagoId, p.MarcaTarjetaId, p.PlanFinanciacionId, p.NumeroReferencia, p.Importe));
}

/// <summary>El receptor que se declara a ARCA.</summary>
public sealed record Receptor(short DocTipo, string DocNro, string Nombre);
