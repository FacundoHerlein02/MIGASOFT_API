using BizArticulos.Commands;
using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizDocumentos.Domain;
using DCCore.Persistence.Generated;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCArticulos.Repository;

public class StockRepository(AppDbContext dbContext, TimeProvider timeProvider) : IStockRepository
{
    private const string IndiceUnicoStock = "UQ_ArticuloStock_Sucursal_Articulo";
    private const int SqlClaveDuplicada = 2601;
    private const int SqlRestriccionUnicaViolada = 2627;

    /// <summary>
    /// Primero el stock, después el kardex. Así, cuando hay que crear una fila de stock y choca con otra creada a la
    /// vez, no queda ningún kardex pendiente en el tracker que un reintento pueda insertar dos veces.
    /// </summary>
    public async Task<ArticuloSinStock?> RegistrarAsync(int userId, MovimientoStock movimiento, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;
        var suma = movimiento.Impacto == ImpactosStock.Suma;

        // Orden fijo de bloqueo: dos movimientos simultáneos bloquean las filas en la misma secuencia y no se traban (deadlock).
        foreach (var linea in movimiento.Lineas.OrderBy(l => l.ArticuloId))
        {
            if (suma)
                await SumarAsync(userId, movimiento.SucursalId, linea, ahoraUtc, ct);
            else if (!await RestarAsync(userId, movimiento.SucursalId, linea, ahoraUtc, ct))
                return await dbContext.Articulo
                    .Where(a => a.Id == linea.ArticuloId)
                    .Select(a => new ArticuloSinStock(a.Id, a.Codigo, a.Descripcion))
                    .SingleAsync(ct);
        }

        // El número de línea es el renglón del documento o, si no viene, el orden en que se cargaron: nunca el de bloqueo.
        dbContext.ArticuloKardex.AddRange(movimiento.Lineas.Select((linea, indice) => new Models.ArticuloKardex
        {
            DocumentoId = movimiento.DocumentoId,
            DocumentoLinea = linea.Renglon ?? (short)(indice + 1),
            ArticuloId = linea.ArticuloId,
            SucursalId = movimiento.SucursalId,
            Impacto = movimiento.Impacto,
            FechaMovimiento = movimiento.FechaMovimiento,
            Cantidad = linea.Cantidad,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc
        }));
        await dbContext.SaveChangesAsync(ct);
        return null;
    }

    // La condición de stock va en el mismo UPDATE: se evalúa con la fila bloqueada. 0 filas = no alcanza (o no hay fila).
    private async Task<bool> RestarAsync(int userId, int sucursalId, LineaStock linea, DateTime ahoraUtc, CancellationToken ct) =>
        await dbContext.ArticuloStock
            .Where(s => s.SucursalId == sucursalId && s.ArticuloId == linea.ArticuloId && s.Stock >= linea.Cantidad)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Stock, x => x.Stock - linea.Cantidad)
                .SetProperty(x => x.UpdatedUserId, userId)
                .SetProperty(x => x.UpdatedDateUtc, ahoraUtc), ct) > 0;

    private async Task SumarAsync(int userId, int sucursalId, LineaStock linea, DateTime ahoraUtc, CancellationToken ct)
    {
        if (await SumarEnFilaExistenteAsync(userId, sucursalId, linea, ahoraUtc, ct))
            return;

        // Primera vez del artículo en la sucursal: se crea la fila con la cantidad.
        var nueva = new Models.ArticuloStock
        {
            SucursalId = sucursalId,
            ArticuloId = linea.ArticuloId,
            Stock = linea.Cantidad,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc
        };
        dbContext.ArticuloStock.Add(nueva);
        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: SqlClaveDuplicada or SqlRestriccionUnicaViolada } sql
                                           && sql.Message.Contains(IndiceUnicoStock))
        {
            // Otro movimiento creó la fila al mismo tiempo (el INSERT esperó a que confirmara). El error solo cancela
            // el INSERT, no la transacción: se suelta la fila que no entró y se suma sobre la que quedó.
            dbContext.Entry(nueva).State = EntityState.Detached;
            if (!await SumarEnFilaExistenteAsync(userId, sucursalId, linea, ahoraUtc, ct))
                throw new InvalidOperationException("La fila de stock chocó con otra que después no se encontró.", ex);
        }
    }

    private async Task<bool> SumarEnFilaExistenteAsync(int userId, int sucursalId, LineaStock linea, DateTime ahoraUtc, CancellationToken ct) =>
        await dbContext.ArticuloStock
            .Where(s => s.SucursalId == sucursalId && s.ArticuloId == linea.ArticuloId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Stock, x => x.Stock + linea.Cantidad)
                .SetProperty(x => x.UpdatedUserId, userId)
                .SetProperty(x => x.UpdatedDateUtc, ahoraUtc), ct) > 0;
}
