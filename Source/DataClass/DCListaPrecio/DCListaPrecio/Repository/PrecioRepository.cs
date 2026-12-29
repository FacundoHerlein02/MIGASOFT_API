using System.Linq.Expressions;
using BizCore.Paginacion;
using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Interfaces;
using BizListaPrecio.QueryResults;
using DCCore.Persistence;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCListaPrecio.Repository;

public class PrecioRepository(AppDbContext dbContext, TimeProvider timeProvider) : IPrecioRepository
{
    private static readonly Dictionary<string, AppError> ErroresPorIndice = new()
    {
        ["UX_ListaPrecioDetalle_Lista_Articulo"] = Errors.ListasPrecio.PreciosDuplicados
    };

    private static readonly Expression<Func<Models.ListaPrecioDetalle, PrecioLista>> APrecioLista = d => new PrecioLista(
        d.Id, d.ArticuloId, d.Articulo.Codigo, d.Articulo.Descripcion, d.Articulo.UnidadMedida.Simbolo, d.Precio, d.RowVersion);

    private DateTime AhoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    private IQueryable<Models.ListaPrecioDetalle> Vigentes(int listaPrecioId) =>
        dbContext.ListaPrecioDetalle.Where(d => d.ListaPrecioId == listaPrecioId && !d.IsDeleted);

    // Dos viajes: el total (para el paginador) y la página.
    public async Task<Pagina<PrecioLista>> GetPaginaAsync(FiltroPrecios filtro, CancellationToken ct)
    {
        var query = Vigentes(filtro.ListaPrecioId).Where(d => !d.Articulo.IsDeleted);

        if (filtro.Texto.Length > 0)
            query = query.Where(d => d.Articulo.Codigo.Contains(filtro.Texto) || d.Articulo.Descripcion.Contains(filtro.Texto));

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(d => d.Articulo.Descripcion).ThenBy(d => d.Id)
            .Skip(ReglasPaginacion.Salteo(filtro.NumeroPagina, filtro.TamanioPagina))
            .Take(filtro.TamanioPagina)
            .Select(APrecioLista)
            .ToListAsync(ct);

        return new Pagina<PrecioLista>(items, filtro.NumeroPagina, filtro.TamanioPagina, total);
    }

    public async Task<IReadOnlyList<PrecioLista>> GetPorIdsAsync(
        int listaPrecioId, IReadOnlyCollection<int> detalleIds, CancellationToken ct) =>
        await Vigentes(listaPrecioId).Where(d => detalleIds.Contains(d.Id))
            .OrderBy(d => d.Articulo.Descripcion).ThenBy(d => d.Id)
            .Select(APrecioLista)
            .ToListAsync(ct);

    public async Task<IReadOnlyDictionary<int, decimal>> GetPreciosAsync(
        int listaPrecioId, IReadOnlyCollection<int> articuloIds, CancellationToken ct) =>
        await Vigentes(listaPrecioId).Where(d => articuloIds.Contains(d.ArticuloId))
            .Select(d => new { d.ArticuloId, d.Precio })
            .ToDictionaryAsync(d => d.ArticuloId, d => d.Precio, ct);

    public async Task<IReadOnlyDictionary<int, string>> GetCodigosArticulosAsync(
        IReadOnlyCollection<int> articuloIds, CancellationToken ct) =>
        await dbContext.Articulo.Where(a => articuloIds.Contains(a.Id) && !a.IsDeleted)
            .Select(a => new { a.Id, a.Codigo })
            .ToDictionaryAsync(a => a.Id, a => a.Codigo, ct);

    // Un único SaveChanges, que ya es atómico: o entran todos o ninguno.
    public async Task<Result<IReadOnlyList<int>>> AddAsync(
        int userId, int listaPrecioId, IReadOnlyList<PrecioNuevo> precios, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        List<Models.ListaPrecioDetalle> filas = [.. precios.Select(p => new Models.ListaPrecioDetalle
        {
            ListaPrecioId = listaPrecioId,
            ArticuloId = p.ArticuloId,
            Precio = p.Precio,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc
        })];

        dbContext.ListaPrecioDetalle.AddRange(filas);
        return await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error
            ? Result<IReadOnlyList<int>>.Failure(error)
            : Result<IReadOnlyList<int>>.Success([.. filas.Select(f => f.Id)]);
    }

    public async Task<Result> UpdateAsync(
        int userId, int listaPrecioId, IReadOnlyList<PrecioModificado> precios, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        int[] ids = [.. precios.Select(p => p.DetalleId)];
        var filas = await Vigentes(listaPrecioId).Where(d => ids.Contains(d.Id)).ToDictionaryAsync(d => d.Id, ct);

        foreach (var precio in precios)
        {
            // Ya no está: otro usuario la quitó después de la validación.
            if (!filas.TryGetValue(precio.DetalleId, out var fila))
                return Result.Failure(Errors.Generales.RegistroModificado);

            // Las filas se leyeron recién: EF tiene que comparar contra la versión que vio quien edita.
            dbContext.Entry(fila).Property(d => d.RowVersion).OriginalValue = precio.RowVersion;
            fila.Precio = precio.Precio;
            fila.UpdatedUserId = userId;
            fila.UpdatedDateUtc = ahoraUtc;
        }

        return await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error ? Result.Failure(error) : Result.Success();
    }

    // ExecuteUpdate no chequea la versión: va a mano en el Where, y 0 filas significa que otro usuario lo modificó.
    public async Task<Result> SoftDeleteAsync(int userId, int listaPrecioId, int detalleId, byte[] rowVersion, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var filas = await Vigentes(listaPrecioId)
            .Where(d => d.Id == detalleId && d.RowVersion == rowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.IsDeleted, true)
                .SetProperty(d => d.DeletedUserId, userId)
                .SetProperty(d => d.DeletedDateUtc, ahoraUtc), ct);

        return filas == 0 ? Result.Failure(Errors.Generales.RegistroModificado) : Result.Success();
    }
}
