using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizDocumentos.Domain;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCArticulos.Repository;

public class MovimientoStockRepository(AppDbContext dbContext) : IMovimientoStockRepository
{
    // Los grupos cuyos documentos son de stock: los demás (ventas, recibos) se ven en su propio módulo.
    private static readonly string[] GruposDeStock = [GruposTipoComprobante.AjustesStock, GruposTipoComprobante.TransferenciasStock];

    public async Task<IReadOnlyList<TipoMovimientoStock>> GetTiposAjusteAsync(CancellationToken ct) =>
        await dbContext.TipoComprobante
            .Where(t => t.TipoComprobanteGrupo.Codigo == GruposTipoComprobante.AjustesStock && t.Activo && !t.IsDeleted)
            .OrderBy(t => t.Descripcion)
            .Select(t => new TipoMovimientoStock(t.Id, t.Codigo, t.Descripcion, t.ImpactoStock, t.TipoComprobanteGrupo.Codigo))
            .ToListAsync(ct);

    /// <summary>Dos consultas proyectadas en secuencia: la cabecera y sus líneas en el orden en que se cargaron.</summary>
    public async Task<MovimientoStockDetalle?> GetDetalleAsync(int documentoId, CancellationToken ct)
    {
        // Los documentos de stock son internos: siempre tienen prefijo, y su tipo siempre tiene impacto.
        var cabecera = await dbContext.Documento
            .Where(d => d.Id == documentoId && GruposDeStock.Contains(d.TipoComprobante.TipoComprobanteGrupo.Codigo))
            .Select(d => new MovimientoStockDetalle(
                d.Id,
                d.TipoComprobanteId,
                d.TipoComprobante.Codigo,
                d.TipoComprobante.Descripcion,
                d.TipoComprobante.ImpactoStock!,
                d.SucursalId,
                d.Sucursal.Descripcion,
                d.Prefijo!,
                d.Numero,
                d.Fecha,
                d.Observaciones,
                d.Anulado,
                Array.Empty<LineaMovimientoStock>()))
            .FirstOrDefaultAsync(ct);

        if (cabecera is null)
            return null;

        var lineas = await dbContext.ArticuloKardex
            .Where(k => k.DocumentoId == documentoId)
            .OrderBy(k => k.DocumentoLinea)
            .Select(k => new LineaMovimientoStock(
                k.DocumentoLinea, k.ArticuloId, k.Articulo.Codigo, k.Articulo.Descripcion, k.Articulo.UnidadMedida.Simbolo, k.Cantidad))
            .ToListAsync(ct);

        return cabecera with { Lineas = lineas };
    }
}
