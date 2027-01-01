using BizCore.Paginacion;
using BizCore.Results;
using BizFacturacion.Commands;
using BizFacturacion.Domain;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;
using BizFacturacion.QueryResults;
using DCCore.Persistence;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCFacturacion.Repository;

public class ComprobanteRepository(AppDbContext dbContext, TimeProvider timeProvider) : IComprobanteRepository
{
    private static readonly Dictionary<string, AppError> ErroresPorIndice = new()
    {
        ["UX_Comprobante_ClaveEmision"] = Errors.Facturacion.ClaveEmisionEnUso
    };

    public async Task<FacturaEmitida?> GetPorClaveAsync(Guid claveEmision, CancellationToken ct)
    {
        var emitida = await dbContext.Comprobante
            .Where(c => c.ClaveEmision == claveEmision)
            .Select(c => new FacturaEmitida(c.Id, c.IdNavigation.CreateUserId, c.IdNavigation.SucursalId, c.ClienteId, c.CondicionVentaId,
                new Receptor(c.ReceptorDocTipo ?? 0, c.ReceptorDocNro ?? "", c.ReceptorNombre ?? ""), Array.Empty<LineaEmitida>(), Array.Empty<PagoEmitido>(),
                c.ClienteCuentaCorrienteId == null ? null : new DeudaEmitida(c.ClienteCuentaCorrienteId.Value, c.CantidadCuotas,
                    c.ComprobanteVencimiento.Sum(v => v.Importe), c.PlanFinanciacion!.Coeficiente)))
            .FirstOrDefaultAsync(ct);

        if (emitida is null)
            return null;

        return emitida with
        {
            Lineas = await dbContext.ComprobanteDetalle
                .Where(d => d.ComprobanteId == emitida.Id && d.ArticuloId != null)
                .OrderBy(d => d.Orden)
                .Select(d => new LineaEmitida(d.ArticuloId!.Value, d.Cantidad, d.PrecioUnitario))
                .ToListAsync(ct),
            Pagos = await dbContext.ComprobanteMedioPago
                .Where(p => p.ComprobanteId == emitida.Id)
                .OrderBy(p => p.Id)
                .Select(p => new PagoEmitido(p.TipoMedioPagoId, p.MarcaTarjetaId, p.PlanFinanciacionId, p.NumeroReferencia, p.Importe,
                    (decimal?)p.PlanFinanciacion!.Coeficiente))
                .ToListAsync(ct)
        };
    }

    public async Task<Result> AddAsync(int userId, Comprobante comprobante, IReadOnlyList<ComprobanteDetalle> renglones,
        IReadOnlyList<ComprobanteMedioPago> pagos, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        // Primero solo la cabecera: si la clave está repetida, choca acá y nada más queda a medio guardar.
        dbContext.Comprobante.Add(new Models.Comprobante
        {
            Id = comprobante.Id,
            ClienteId = comprobante.ClienteId,
            ClienteCuentaCorrienteId = comprobante.ClienteCuentaCorrienteId,
            MonedaId = comprobante.MonedaId,
            Cotizacion = comprobante.Cotizacion,
            CondicionVentaId = comprobante.CondicionVentaId,
            PlanFinanciacionId = comprobante.PlanFinanciacionId,
            CantidadCuotas = comprobante.CantidadCuotas,
            ClaveEmision = comprobante.ClaveEmision,
            SubTotal = comprobante.SubTotal,
            Descuento = comprobante.Descuento,
            NetoGravado = comprobante.NetoGravado,
            NoGravado = comprobante.NoGravado,
            Exento = comprobante.Exento,
            IVA = comprobante.IVA,
            OtrosTributos = comprobante.OtrosTributos,
            Total = comprobante.Total,
            AfectaStock = comprobante.AfectaStock,
            ReceptorDocTipo = comprobante.ReceptorDocTipo,
            ReceptorDocNro = comprobante.ReceptorDocNro,
            ReceptorNombre = comprobante.ReceptorNombre,
            ReceptorCategoriaIVAId = comprobante.ReceptorCategoriaIVAId
        });
        if (await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error)
            return Result.Failure(error);

        dbContext.ComprobanteDetalle.AddRange(renglones.Select(r => new Models.ComprobanteDetalle
        {
            ComprobanteId = comprobante.Id,
            Orden = r.Orden,
            TipoRenglon = r.TipoRenglon,
            ArticuloId = r.ArticuloId,
            UnidadSimbolo = r.UnidadSimbolo,
            DetalleOrigenId = r.DetalleOrigenId,
            Descripcion = r.Descripcion,
            Cantidad = r.Cantidad,
            PrecioUnitario = r.PrecioUnitario,
            Descuento = r.Descuento,
            TratamientoIVA = r.TratamientoIVA,
            AlicuotaIVAId = r.AlicuotaIVAId,
            AlicuotaIVA = r.AlicuotaIVA,
            Neto = r.Neto,
            IVA = r.IVA,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc
        }));
        dbContext.ComprobanteMedioPago.AddRange(pagos.Select(p => new Models.ComprobanteMedioPago
        {
            ComprobanteId = comprobante.Id,
            TipoMedioPagoId = p.TipoMedioPagoId,
            Importe = p.Importe,
            MarcaTarjetaId = p.MarcaTarjetaId,
            PlanFinanciacionId = p.PlanFinanciacionId,
            ChequeId = p.ChequeId,
            NumeroReferencia = p.NumeroReferencia,
            Observaciones = p.Observaciones,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc
        }));
        await dbContext.SaveChangesAsync(ct);
        return Result.Success();
    }

    /// <summary>Cada tabla hija en su consulta: un solo JOIN de todas multiplicaría las filas y los importes.</summary>
    public async Task<ComprobanteConsultado?> GetDetalleAsync(int id, CancellationToken ct)
    {
        var cabecera = await dbContext.Comprobante
            .Where(c => c.Id == id)
            .Select(c => new CabeceraComprobante
            {
                Id = c.Id,
                TipoCodigo = c.IdNavigation.TipoComprobante.Codigo,
                TipoDescripcion = c.IdNavigation.TipoComprobante.Descripcion,
                Letra = c.IdNavigation.TipoComprobante.Letra,
                PuntoVenta = c.IdNavigation.PuntoVenta,
                Numero = c.IdNavigation.Numero,
                Fecha = c.IdNavigation.Fecha,
                SucursalId = c.IdNavigation.SucursalId,
                Sucursal = c.IdNavigation.Sucursal.Descripcion,
                ClienteId = c.ClienteId,
                Cliente = c.Cliente.RazonSocial,
                ReceptorDocTipo = c.ReceptorDocTipo,
                ReceptorDocNro = c.ReceptorDocNro,
                ReceptorNombre = c.ReceptorNombre,
                ReceptorCategoriaIVA = c.ReceptorCategoriaIVA!.Descripcion,
                CondicionVentaId = c.CondicionVentaId,
                CondicionVenta = c.CondicionVenta!.Descripcion,
                CuentaCorrienteId = c.ClienteCuentaCorrienteId,
                Titular = c.ClienteCuentaCorriente!.Cliente.RazonSocial,
                PlanPropio = c.PlanFinanciacion!.Descripcion,
                Moneda = c.Moneda.Codigo,
                Cotizacion = c.Cotizacion,
                Observaciones = c.IdNavigation.Observaciones,
                DocumentoOrigenId = c.IdNavigation.DocumentoOrigenId,
                SubTotal = c.SubTotal,
                Descuento = c.Descuento,
                NetoGravado = c.NetoGravado,
                NoGravado = c.NoGravado,
                Exento = c.Exento,
                IVA = c.IVA,
                OtrosTributos = c.OtrosTributos,
                Total = c.Total
            })
            .FirstOrDefaultAsync(ct);

        if (cabecera is null)
            return null;

        var renglones = await dbContext.ComprobanteDetalle
            .Where(d => d.ComprobanteId == id)
            .OrderBy(d => d.Orden)
            .Select(d => new RenglonComprobante(d.Orden, d.TipoRenglon, d.ArticuloId, d.Articulo!.Codigo, d.UnidadSimbolo, d.Descripcion, d.Cantidad,
                d.PrecioUnitario, d.Descuento, d.TratamientoIVA, d.AlicuotaIVA, d.Neto, d.IVA))
            .ToListAsync(ct);

        var pagos = await dbContext.ComprobanteMedioPago
            .Where(p => p.ComprobanteId == id)
            .OrderBy(p => p.Id)
            .Select(p => new PagoComprobante(p.TipoMedioPagoId, p.TipoMedioPago.Descripcion, p.Importe, p.MarcaTarjeta!.Descripcion,
                p.PlanFinanciacion!.Descripcion, (short?)p.PlanFinanciacion.CantidadCuotas, p.NumeroReferencia))
            .ToListAsync(ct);

        var tributos = await dbContext.DocumentoTributo
            .Where(t => t.DocumentoId == id)
            .OrderBy(t => t.TipoTributo.Descripcion).ThenBy(t => t.Provincia!.Nombre).ThenBy(t => t.Id)
            .Select(t => new TributoComprobante(t.TipoTributo.Descripcion, t.Provincia!.Nombre, t.BaseImponible, t.Alicuota, t.Importe))
            .ToListAsync(ct);

        var cuotas = await dbContext.ComprobanteVencimiento
            .Where(v => v.ComprobanteId == id)
            .OrderBy(v => v.NumeroCuota)
            .Select(v => new CuotaComprobante(v.NumeroCuota, v.FechaVencimiento, v.Importe))
            .ToListAsync(ct);

        return new ComprobanteConsultado(cabecera, renglones, pagos, tributos, cuotas);
    }

    public async Task<Pagina<ComprobanteResumen>> GetPaginaAsync(FiltroComprobantes filtro, CancellationToken ct)
    {
        var query = dbContext.Comprobante.AsQueryable();

        if (filtro.Desde is { } desde)
            query = query.Where(c => c.IdNavigation.Fecha >= desde);

        if (filtro.Hasta is { } hasta)
            query = query.Where(c => c.IdNavigation.Fecha <= hasta);

        if (filtro.ClienteId is { } clienteId)
            query = query.Where(c => c.ClienteId == clienteId);

        if (filtro.Tipo is { } tipo)
            query = query.Where(c => c.IdNavigation.TipoComprobante.Codigo == tipo);

        if (filtro.Numero is { } numero)
            query = query.Where(c => c.IdNavigation.Numero == numero);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(c => c.IdNavigation.Fecha).ThenByDescending(c => c.Id)
            .Skip(ReglasPaginacion.Salteo(filtro.NumeroPagina, filtro.TamanioPagina))
            .Take(filtro.TamanioPagina)
            .Select(c => new ComprobanteResumen(c.Id, c.IdNavigation.TipoComprobante.Codigo, c.IdNavigation.TipoComprobante.Letra,
                c.IdNavigation.PuntoVenta, c.IdNavigation.Numero, c.IdNavigation.Fecha, c.ClienteId, c.Cliente.RazonSocial,
                c.ReceptorNombre, c.CondicionVenta!.Descripcion, c.IVA, c.OtrosTributos, c.Total))
            .ToListAsync(ct);

        return new Pagina<ComprobanteResumen>(items, filtro.NumeroPagina, filtro.TamanioPagina, total);
    }
}
