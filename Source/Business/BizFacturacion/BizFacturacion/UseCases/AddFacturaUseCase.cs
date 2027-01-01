using BizArticulos.Commands;
using BizArticulos.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Domain;
using BizCuentasCorrientes.UseCases;
using BizDocumentos.Commands;
using BizDocumentos.Domain;
using BizDocumentos.UseCases;
using BizFacturacion.Commands;
using BizFacturacion.Domain;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;
using BizFacturacion.QueryResults;
using BizListaPrecio.Commands;
using BizListaPrecio.QueryResults;
using BizListaPrecio.UseCases;

namespace BizFacturacion.UseCases;

/// <summary>
/// Emite una factura de contado, con tarjeta o a cuenta corriente: calcula la letra y los importes, toma el número, guarda los
/// renglones, los pagos y las cuotas y descuenta el stock, todo o nada. El mismo pedido dos veces devuelve la misma factura.
/// </summary>
public class AddFacturaUseCase(
    IUnitOfWork unitOfWork,
    IReferenciasFactura referencias,
    ICondicionVentaRepository condiciones,
    ITipoMedioPagoRepository mediosPago,
    IMarcaTarjetaRepository marcas,
    IPlanFinanciacionRepository planes,
    IComprobanteRepository comprobantes,
    ResolvedorPrecios resolvedorPrecios,
    EmisorDocumentos emisor,
    RegistradorStock registrador,
    RegistradorDeuda registradorDeuda,
    ParametrosFacturacion parametros,
    TimeProvider timeProvider)
{
    public async Task<Result<ComprobanteConsultado>> ExecuteAsync(AltaFacturaCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<ComprobanteConsultado>.Failure(Errors.Generales.UsuarioRequerido);

        comando = Normalizar(comando);

        // Antes de validar: un reintento devuelve la factura aunque ya no quede stock o haya cambiado un precio.
        if (await comprobantes.GetPorClaveAsync(comando.ClaveEmision, ct) is { } emitida)
            return await ResponderEmitidaAsync(emitida, comando, ct);

        var venta = await PrepararAsync(comando, ct);
        if (!venta.IsSuccess)
            return venta.ToFailure<ComprobanteConsultado>();

        var emision = await EmitirAsync(comando, venta.Value!, ct);
        if (emision.IsSuccess)
            return Result<ComprobanteConsultado>.Success(await DetalleAsync(emision.Value, ct));

        // El mismo pedido llegó dos veces a la vez: este esperó, se deshizo, y responde con la factura del otro. Se mira ante
        // cualquier error: pudo frenarlo la clave, o el límite de crédito que ya consumió el otro.
        return await comprobantes.GetPorClaveAsync(comando.ClaveEmision, ct) is { } ganadora
            ? await ResponderEmitidaAsync(ganadora, comando, ct)
            : emision.ToFailure<ComprobanteConsultado>();
    }

    private static AltaFacturaCommand Normalizar(AltaFacturaCommand comando) => comando with
    {
        Pagos = [.. comando.Pagos.Select(p => p with
        {
            NumeroReferencia = string.IsNullOrWhiteSpace(p.NumeroReferencia) ? null : p.NumeroReferencia.Trim()
        })]
    };

    private async Task<Result<ComprobanteConsultado>> ResponderEmitidaAsync(
        FacturaEmitida emitida, AltaFacturaCommand comando, CancellationToken ct) =>
        ReglasFactura.EsLaMisma(emitida, comando)
            ? Result<ComprobanteConsultado>.Success(await DetalleAsync(emitida.Id, ct))
            : Result<ComprobanteConsultado>.Failure(Errors.Facturacion.ClaveEmisionEnUso);

    /// <summary>Todo lo que se lee y se calcula antes de abrir la transacción, que tiene que ser corta.</summary>
    private async Task<Result<Venta>> PrepararAsync(AltaFacturaCommand comando, CancellationToken ct)
    {
        if (!comando.PuedeCambiarPrecio && comando.Lineas.Any(l => l.DescuentoPorcentaje > 0))
            return Result<Venta>.Failure(Errors.Facturacion.CambioPrecioSinPermiso);

        // Validaciones independientes: se acumulan para devolver todos los errores juntos.
        var notificacion = new Notificacion();

        var sucursal = await referencias.GetSucursalAsync(comando.SucursalId, ct);
        if (sucursal is null)
            notificacion.Agregar(Errors.Facturacion.ReferenciaInexistente("la sucursal", comando.SucursalId));

        var cliente = await ResolverClienteAsync(comando.ClienteId, sucursal, notificacion, ct);
        var condicion = await ValidarCondicionAsync(comando.CondicionVentaId, notificacion, ct);
        // Un catálogo chico: se lee completo, para los pagos con tarjeta y para la cuenta corriente.
        var planesActivos = await planes.GetAllAsync(incluirInactivos: false, ct);
        var pagos = await ResolverPagosAsync(comando.Pagos, planesActivos.ToDictionary(p => p.Id), notificacion, ct);
        var financiacion = condicion is null
            ? null
            : ResolverFinanciacion(comando.CuentaCorriente, condicion, cliente, planesActivos, notificacion);
        if (condicion is not null && pagos is not null)
            notificacion.Agregar(ReglasPago.Validar(condicion.Codigo, pagos));

        var monedaId = await referencias.GetMonedaIdAsync(ReglasFactura.CodigoMoneda, ct)
            ?? throw new InvalidOperationException($"Falta la moneda '{ReglasFactura.CodigoMoneda}'.");

        var articulos = await ValidarArticulosAsync(comando.Lineas, notificacion, ct);
        IReadOnlyDictionary<int, PrecioResuelto>? precios = null;
        if (cliente is not null && articulos is not null)
        {
            var resueltos = await resolvedorPrecios.ExecuteAsync(new ConsultaPreciosCliente(
                cliente.Id, monedaId, comando.ListaPrecioId, [.. articulos.Keys]), ct);
            notificacion.Agregar(resueltos);
            precios = resueltos.IsSuccess ? resueltos.Value!.ToDictionary(p => p.ArticuloId) : null;
        }

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<Venta>();

        // Mandar el mismo precio de la lista no es cambiarlo.
        if (!comando.PuedeCambiarPrecio
            && comando.Lineas.Any(l => l.PrecioUnitario is { } precio && precio != precios![l.ArticuloId].Precio))
            return Result<Venta>.Failure(Errors.Facturacion.CambioPrecioSinPermiso);

        return await CalcularAsync(comando, cliente!, condicion!, pagos!, financiacion, articulos!, precios!, monedaId, ct);
    }

    /// <summary>El cliente elegido o, si no vino, el consumidor final de la sucursal. null si no se sabe a quién se le vende.</summary>
    private async Task<ClienteVenta?> ResolverClienteAsync(
        int? clienteElegido, SucursalVenta? sucursal, Notificacion notificacion, CancellationToken ct)
    {
        if ((clienteElegido ?? sucursal?.ClienteConsumidorFinalId) is not { } clienteId)
        {
            // Si la sucursal no existe, ese ya es el error.
            if (sucursal is not null)
                notificacion.Agregar(Errors.Facturacion.SucursalSinConsumidorFinal);
            return null;
        }

        var cliente = await referencias.GetClienteAsync(clienteId, ct);
        if (cliente is null)
        {
            notificacion.Agregar(Errors.Facturacion.ReferenciaInexistente("el cliente", clienteId));
            return null;
        }

        // Si al asignado le sacaron la marca mientras se lo elegía, la venta sin datos saldría a su CUIT.
        if (clienteElegido is null && !cliente.EsConsumidorFinal)
        {
            notificacion.Agregar(Errors.Facturacion.SucursalSinConsumidorFinal);
            return null;
        }

        if (!cliente.Activo)
            notificacion.Agregar(Errors.Facturacion.ClienteInactivo);

        // El de otra sucursal mezclaría las ventas de las dos.
        if (cliente.EsConsumidorFinal && sucursal is not null && sucursal.ClienteConsumidorFinalId != cliente.Id)
            notificacion.Agregar(Errors.Facturacion.ConsumidorFinalNoCorresponde);

        return cliente;
    }

    private async Task<CondicionVenta?> ValidarCondicionAsync(int condicionVentaId, Notificacion notificacion, CancellationToken ct)
    {
        var condicion = await condiciones.GetByIdAsync(condicionVentaId, ct);
        if (!condicion.IsSuccess || !condicion.Value!.Activo)
        {
            notificacion.Agregar(Errors.Facturacion.ReferenciaInexistente("la condición de venta", condicionVentaId));
            return null;
        }

        return condicion.Value;
    }

    /// <summary>Lo que se financia y con qué plan. null si la venta no es a cuenta corriente o si algo está mal.</summary>
    private static FinanciacionPropia? ResolverFinanciacion(VentaCuentaCorriente? pedido, CondicionVenta condicion,
        ClienteVenta? cliente, IReadOnlyList<PlanFinanciacion> planesActivos, Notificacion notificacion)
    {
        if (!condicion.RequiereCuentaCorriente)
        {
            if (pedido is not null)
                notificacion.Agregar(Errors.Facturacion.CuentaCorrienteNoCorresponde);
            return null;
        }

        // No se sabe quién compró: no hay a quién reclamarle la deuda.
        if (cliente is { EsConsumidorFinal: true })
            notificacion.Agregar(Errors.CuentasCorrientes.ConsumidorFinal);

        if (pedido is null)
        {
            notificacion.Agregar(Errors.Facturacion.CuentaCorrienteRequerida);
            return null;
        }

        // Propio hay uno solo por cantidad de cuotas: lo garantiza UX_PlanFinanciacion_CuentaCorriente.
        if (planesActivos.SingleOrDefault(p => p.MarcaTarjetaId is null && p.CantidadCuotas == pedido.CantidadCuotas) is { } plan)
            return new FinanciacionPropia(pedido, plan);

        notificacion.Agregar(Errors.Facturacion.PlanPropioInexistente(pedido.CantidadCuotas));
        return null;
    }

    /// <summary>null si algún medio, marca o plan no existe o está inactivo. Son catálogos chicos: se leen completos.</summary>
    private async Task<IReadOnlyList<PagoResuelto>?> ResolverPagosAsync(IReadOnlyList<PagoVenta> pagos,
        IReadOnlyDictionary<int, PlanFinanciacion> planesActivos, Notificacion notificacion, CancellationToken ct)
    {
        var medios = (await mediosPago.GetAllAsync(ct)).ToDictionary(m => m.Id);
        var marcaIds = (await marcas.GetAllAsync(incluirInactivas: false, ct)).Select(m => m.Id).ToHashSet();

        var inexistentes = pagos.Where(p => !medios.ContainsKey(p.TipoMedioPagoId))
            .Select(p => ("el medio de pago", p.TipoMedioPagoId))
            .Concat(pagos.Select(p => p.MarcaTarjetaId).OfType<int>().Where(id => !marcaIds.Contains(id)).Select(id => ("la marca de tarjeta", id)))
            .Concat(pagos.Select(p => p.PlanFinanciacionId).OfType<int>().Where(id => !planesActivos.ContainsKey(id)).Select(id => ("el plan de financiación", id)))
            .Distinct()
            .ToList();

        foreach (var (campo, id) in inexistentes)
            notificacion.Agregar(Errors.Facturacion.ReferenciaInexistente(campo, id));

        return inexistentes.Count > 0
            ? null
            : [.. pagos.Select(p => new PagoResuelto(
                p, medios[p.TipoMedioPagoId], p.PlanFinanciacionId is { } planId ? planesActivos[planId] : null))];
    }

    /// <summary>Los artículos por Id. null si alguno no existe.</summary>
    private async Task<IReadOnlyDictionary<int, ArticuloVenta>?> ValidarArticulosAsync(
        IReadOnlyList<LineaVenta> lineas, Notificacion notificacion, CancellationToken ct)
    {
        int[] ids = [.. lineas.Select(l => l.ArticuloId).Distinct()];
        var articulos = (await referencias.GetArticulosAsync(ids, ct)).ToDictionary(a => a.Id);

        foreach (var id in ids)
        {
            if (!articulos.TryGetValue(id, out var articulo))
                notificacion.Agregar(Errors.Facturacion.ReferenciaInexistente("el artículo", id));
            else if (!articulo.Activo)
                notificacion.Agregar(Errors.Articulos.ArticuloInactivo(articulo.Codigo));
        }

        return articulos.Count == ids.Length ? articulos : null;
    }

    private async Task<Result<Venta>> CalcularAsync(
        AltaFacturaCommand comando, ClienteVenta cliente, CondicionVenta condicion, IReadOnlyList<PagoResuelto> pagos,
        FinanciacionPropia? financiacion, IReadOnlyDictionary<int, ArticuloVenta> articulos, IReadOnlyDictionary<int, PrecioResuelto> precios, int monedaId, CancellationToken ct)
    {
        var calculo = CalculadoraFactura.CalcularArticulos([.. comando.Lineas.Select(l =>
        {
            var articulo = articulos[l.ArticuloId];
            return new RenglonVenta(l.Cantidad, l.PrecioUnitario ?? precios[l.ArticuloId].Precio, l.DescuentoPorcentaje,
                articulo.TratamientoIVA, articulo.AlicuotaIVAId, articulo.AlicuotaIVA);
        })], condicion.DescuentoPorcentaje);
        if (!calculo.IsSuccess)
            return calculo.ToFailure<Venta>();

        var vendidos = calculo.Value!;
        var importe = ReglasPago.ValidarImporte(comando.Pagos, financiacion?.Pedido.Importe ?? 0, CalculadoraFactura.Totalizar(vendidos).Total);
        if (!importe.IsSuccess)
            return importe.ToFailure<Venta>();

        List<(string Plan, decimal Importe)> conInteres = [.. pagos.Where(p => p.Interes > 0).Select(p => (p.Plan!.Descripcion, p.Interes))];
        if (financiacion is { Interes: > 0 })
            conInteres.Add((financiacion.Plan.Descripcion, financiacion.Interes));
        var intereses = CalculadoraFactura.CalcularIntereses(vendidos, [.. conInteres.Select(i => i.Importe)]);

        // Primero los artículos, en el orden en que se cargaron, y al final los intereses.
        List<ComprobanteDetalle> renglones = [.. vendidos.Select((r, i) =>
            NuevoRenglon(r, orden: i + 1, articulos[comando.Lineas[i].ArticuloId].Descripcion, articulos[comando.Lineas[i].ArticuloId]))];
        foreach (var (interes, conceptos) in conInteres.Zip(intereses))
            foreach (var concepto in conceptos)
                renglones.Add(NuevoRenglon(concepto, renglones.Count + 1, $"Interés {interes.Plan}", articulo: null));

        var totales = CalculadoraFactura.Totalizar([.. vendidos, .. intereses.SelectMany(i => i)]);
        var receptor = ReglasFactura.ResolverReceptor(cliente, comando.Receptor, totales.Total, parametros);
        if (!receptor.IsSuccess)
            return receptor.ToFailure<Venta>();

        // Letra o tipo sin contemplar: falta una regla o una semilla, no es un error de quien vende.
        var tipo = ReglasFactura.TipoFactura(cliente.LetraFactura)
            ?? throw new InvalidOperationException($"No hay tipo de factura para la letra '{cliente.LetraFactura}'.");
        var tipoId = await referencias.GetTipoComprobanteIdAsync(tipo, ct)
            ?? throw new InvalidOperationException($"Falta el tipo de comprobante '{tipo}'.");

        // Solo lo que controla stock: un servicio se factura y no mueve mercadería.
        LineaStock[] stock = [.. renglones
            .Where(r => r.ArticuloId is { } id && articulos[id].ControlaStock)
            .Select(r => new LineaStock(r.ArticuloId!.Value, r.Cantidad, r.Orden))];

        return Result<Venta>.Success(new Venta(cliente, tipoId, monedaId, receptor.Value!, totales, renglones, pagos, financiacion, stock));
    }

    /// <summary>Sin artículo es un interés: una venta no tiene otros conceptos.</summary>
    private static ComprobanteDetalle NuevoRenglon(RenglonCalculado calculado, int orden, string descripcion, ArticuloVenta? articulo) => new()
    {
        Orden = (short)orden,
        TipoRenglon = articulo is null ? TiposRenglon.Interes : TiposRenglon.Articulo,
        ArticuloId = articulo?.Id,
        UnidadSimbolo = articulo?.UnidadSimbolo,
        Descripcion = descripcion,
        Cantidad = calculado.Cantidad,
        PrecioUnitario = calculado.PrecioUnitario,
        Descuento = calculado.Descuento,
        TratamientoIVA = calculado.TratamientoIVA,
        AlicuotaIVAId = calculado.AlicuotaIVAId,
        AlicuotaIVA = calculado.AlicuotaIVA,
        Neto = calculado.Neto,
        IVA = calculado.IVA
    };

    // Número, comprobante, deuda y stock juntos: si algo falla, se deshace todo y no se consume ningún número.
    private async Task<Result<int>> EmitirAsync(AltaFacturaCommand comando, Venta venta, CancellationToken ct)
    {
        var ahora = timeProvider.GetLocalNow().DateTime;
        var fecha = DateOnly.FromDateTime(ahora);

        var calendario = ArmarCuotas(venta.Financiacion, fecha);
        if (!calendario.IsSuccess)
            return calendario.ToFailure<int>();
        var cuotas = calendario.Value!;

        return await unitOfWork.ExecuteInTransactionAsync<Result<int>>(async token =>
        {
            // La cuenta antes que el número: si no alcanza el límite, no se hace esperar a las demás ventas del punto de venta.
            if (venta.Financiacion is { } financiacion)
            {
                var autorizacion = await registradorDeuda.AutorizarAsync(new CompraCuentaCorriente(
                    financiacion.Pedido.CuentaCorrienteId, venta.Cliente.Id, venta.MonedaId, financiacion.Deuda), token);
                if (!autorizacion.IsSuccess)
                    return autorizacion.ToFailure<int>();
            }

            var documento = await emisor.EmitirAsync(new EmisionDocumento(comando.UserId, ObjetosSecuencia.Comprobante,
                venta.TipoComprobanteId, comando.SucursalId, fecha, comando.Observaciones), token);
            if (!documento.IsSuccess)
                return documento.ToFailure<int>();
            var id = documento.Value!.Id;

            var alta = await comprobantes.AddAsync(comando.UserId, NuevoComprobante(id, comando, venta), venta.Renglones,
                [.. venta.Pagos.Select(NuevoPago)], token);
            if (!alta.IsSuccess)
                return alta.ToFailure<int>();

            if (cuotas.Count > 0)
                await registradorDeuda.RegistrarAsync(comando.UserId, id, cuotas, token);

            if (venta.Stock.Count > 0)
            {
                var registro = await registrador.RegistrarAsync(comando.UserId,
                    new MovimientoStock(id, comando.SucursalId, ImpactosStock.Resta, ahora, venta.Stock), token);
                if (!registro.IsSuccess)
                    return registro.ToFailure<int>();
            }

            return Result<int>.Success(id);
        }, ct);
    }

    /// <summary>Las cuotas de lo financiado, con su interés. Vacío si la venta no es a cuenta corriente.</summary>
    private static Result<IReadOnlyList<Cuota>> ArmarCuotas(FinanciacionPropia? financiacion, DateOnly fecha) =>
        financiacion is null
            ? Result<IReadOnlyList<Cuota>>.Success([])
            : CalendarioCuotas.Armar(financiacion.Deuda, financiacion.Plan.CantidadCuotas, fecha,
                financiacion.Plan.MesesPrimerVencimiento, financiacion.Plan.MesesEntreVencimientos);

    private static Comprobante NuevoComprobante(int id, AltaFacturaCommand comando, Venta venta) => new()
    {
        Id = id,
        ClienteId = venta.Cliente.Id,
        ClienteCuentaCorrienteId = venta.Financiacion?.Pedido.CuentaCorrienteId,
        MonedaId = venta.MonedaId,
        Cotizacion = 1,
        CondicionVentaId = comando.CondicionVentaId,
        PlanFinanciacionId = venta.Financiacion?.Plan.Id,
        CantidadCuotas = venta.Financiacion?.Plan.CantidadCuotas ?? 1,
        ClaveEmision = comando.ClaveEmision,
        SubTotal = venta.Totales.SubTotal,
        Descuento = venta.Totales.Descuento,
        NetoGravado = venta.Totales.NetoGravado,
        NoGravado = venta.Totales.NoGravado,
        Exento = venta.Totales.Exento,
        IVA = venta.Totales.IVA,
        Total = venta.Totales.Total,
        AfectaStock = true,
        ReceptorDocTipo = venta.Receptor.DocTipo,
        ReceptorDocNro = venta.Receptor.DocNro,
        ReceptorNombre = venta.Receptor.Nombre,
        ReceptorCategoriaIVAId = venta.Cliente.CategoriaIVAId
    };

    private static ComprobanteMedioPago NuevoPago(PagoResuelto resuelto) => new()
    {
        TipoMedioPagoId = resuelto.Pago.TipoMedioPagoId,
        Importe = resuelto.Pago.Importe + resuelto.Interes,
        MarcaTarjetaId = resuelto.Pago.MarcaTarjetaId,
        PlanFinanciacionId = resuelto.Pago.PlanFinanciacionId,
        NumeroReferencia = resuelto.Pago.NumeroReferencia
    };

    private async Task<ComprobanteConsultado> DetalleAsync(int id, CancellationToken ct) =>
        await comprobantes.GetDetalleAsync(id, ct)
        ?? throw new InvalidOperationException($"No se encontró el comprobante {id} recién emitido.");

    /// <summary>La venta ya validada y calculada, lista para grabar.</summary>
    private sealed record Venta(
        ClienteVenta Cliente, int TipoComprobanteId, int MonedaId, Receptor Receptor, TotalesFactura Totales,
        IReadOnlyList<ComprobanteDetalle> Renglones, IReadOnlyList<PagoResuelto> Pagos, FinanciacionPropia? Financiacion,
        IReadOnlyList<LineaStock> Stock);
}
