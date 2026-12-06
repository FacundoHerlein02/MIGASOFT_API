using BizArticulos.Commands;
using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizCore.Paginacion;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCArticulos.Repository;

// Cada consulta hace dos viajes: el total (para el paginador) y la página. Sin tracking: proyectan con Select.
public class ConsultasStockRepository(AppDbContext dbContext) : IConsultasStockRepository
{
    public async Task<Pagina<StockArticulo>> GetStockAsync(FiltroStock filtro, CancellationToken ct)
    {
        var query = dbContext.ArticuloStock.Where(s => !s.Articulo.IsDeleted && !s.Sucursal.IsDeleted);

        if (filtro.SucursalId is { } sucursalId)
            query = query.Where(s => s.SucursalId == sucursalId);

        if (filtro.ArticuloId is { } articuloId)
            query = query.Where(s => s.ArticuloId == articuloId);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(s => s.Sucursal.Descripcion).ThenBy(s => s.Articulo.Descripcion).ThenBy(s => s.Id)
            .Skip(ReglasPaginacion.Salteo(filtro.NumeroPagina, filtro.TamanioPagina))
            .Take(filtro.TamanioPagina)
            .Select(s => new StockArticulo(
                s.SucursalId, s.Sucursal.Descripcion, s.ArticuloId, s.Articulo.Codigo, s.Articulo.Descripcion,
                s.Articulo.UnidadMedida.Simbolo, s.Stock))
            .ToListAsync(ct);

        return new Pagina<StockArticulo>(items, filtro.NumeroPagina, filtro.TamanioPagina, total);
    }

    public async Task<Pagina<MovimientoKardex>> GetKardexAsync(FiltroKardex filtro, CancellationToken ct)
    {
        var query = dbContext.ArticuloKardex.AsQueryable();

        if (filtro.ArticuloId is { } articuloId)
            query = query.Where(k => k.ArticuloId == articuloId);

        if (filtro.SucursalId is { } sucursalId)
            query = query.Where(k => k.SucursalId == sucursalId);

        if (filtro.TipoComprobanteId is { } tipoId)
            query = query.Where(k => k.Documento.TipoComprobanteId == tipoId);

        // Días completos: desde las 0 h del primero hasta antes de las 0 h del día siguiente al último.
        if (filtro.Desde is { } desde)
        {
            var inicio = desde.ToDateTime(TimeOnly.MinValue);
            query = query.Where(k => k.FechaMovimiento >= inicio);
        }

        if (filtro.Hasta is { } hasta)
        {
            var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(k => k.FechaMovimiento < fin);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(k => k.FechaMovimiento).ThenByDescending(k => k.Id)
            .Skip(ReglasPaginacion.Salteo(filtro.NumeroPagina, filtro.TamanioPagina))
            .Take(filtro.TamanioPagina)
            .Select(k => new MovimientoKardex(
                k.Id,
                k.DocumentoId,
                k.Documento.TipoComprobante.Codigo,
                k.Documento.Prefijo,
                k.Documento.PuntoVenta,
                k.Documento.Numero,
                k.Documento.Anulado,
                k.FechaMovimiento,
                k.SucursalId,
                k.Sucursal.Descripcion,
                k.ArticuloId,
                k.Articulo.Codigo,
                k.Articulo.Descripcion,
                k.Impacto,
                k.Cantidad))
            .ToListAsync(ct);

        return new Pagina<MovimientoKardex>(items, filtro.NumeroPagina, filtro.TamanioPagina, total);
    }
}
