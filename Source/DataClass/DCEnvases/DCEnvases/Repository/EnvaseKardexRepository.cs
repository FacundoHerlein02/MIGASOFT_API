using BizCore.Results;
using BizEnvases.Domain;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCEnvases.Repository;

public class EnvaseKardexRepository : IEnvaseKardexRepository
{
    private readonly AppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private DateTime AhoraUtc => _timeProvider.GetUtcNow().UtcDateTime;
    public EnvaseKardexRepository(AppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<IEnumerable<EnvaseKardex>> GetByClienteAsync(int clienteId, CancellationToken ct)
    {
        return await _dbContext.EnvaseKardex.Where(e => e.ClienteId == clienteId)
                                        .Select(e => new EnvaseKardex
                                        {
                                            Id = e.Id,
                                            ClienteId = e.ClienteId,
                                            EnvaseId = e.EnvaseId,
                                            SucursalId = e.SucursalId,
                                            TipoMovimientoId = e.TipoMovimientoId,
                                            FechaMovimiento = e.FechaMovimiento,
                                            Cantidad = e.Cantidad,
                                            Observaciones = e.Observaciones
                                        }).ToListAsync(ct);
    }

    public async Task<Result<EnvaseKardex>> GetByIdAsync(int id, CancellationToken ct)
    {
        var model = await _dbContext.EnvaseKardex
            .Where(e => e.Id==id)
            .Select(e => new EnvaseKardex
            {
                Id = e.Id,
                ClienteId = e.ClienteId,
                EnvaseId = e.EnvaseId,
                SucursalId = e.SucursalId,
                TipoMovimientoId = e.TipoMovimientoId,
                FechaMovimiento = e.FechaMovimiento,
                Cantidad = e.Cantidad,
                Observaciones = e.Observaciones
            })
            .FirstOrDefaultAsync(ct);

        return model is null
            ? Result<EnvaseKardex>.Failure(Errors.Envases.MovimientoNoEncontrado(id))
            : Result<EnvaseKardex>.Success(model);
    }    

    public async Task<IEnumerable<EnvaseKardexMovimientosQueryResult>> GetAllMovimientosKardexAsync(int clienteId, CancellationToken ct)
    {
        // Sin Include: el Select hace los JOIN. El kardex es historia: muestra también movimientos de datos ya dados de baja.
        var query = _dbContext.EnvaseKardex.AsQueryable();

        if (clienteId > 0)
            query = query.Where(x => x.ClienteId == clienteId);

        return await query
            .OrderBy(x => x.FechaMovimiento)
            .ThenBy(x => x.Sucursal)
            .ThenBy(x => x.Cliente)
            .Select(x => new EnvaseKardexMovimientosQueryResult
            {
                Id = x.Id,
                FechaMovimiento= x.FechaMovimiento,
                ClienteId = x.ClienteId,
                RazonSocial= x.Cliente!.RazonSocial,
                CUIT=x.Cliente.CUIT,
                SucursalId = x.SucursalId,
                Sucursal=x.Sucursal.Descripcion, 
                TipoMovimientoId=x.TipoMovimiento.Id,
                Movimiento=x.TipoMovimiento.Descripcion,
                EnvaseId = x.EnvaseId,
                CodEnvase = x.Envase.Codigo,
                Envase = x.Envase.Descripcion,
                Cantidad = x.Cantidad,
                Observaciones=x.Observaciones
            })
            .ToListAsync(ct);
    }       

    public async Task<ResultadoRegistroKardex> RegistrarMovimientosAsync(
        int userId,
        IReadOnlyList<EnvaseKardex> movimientos,
        IReadOnlyList<DeltaStock> deltasStock,
        IReadOnlyList<DeltaSaldo> deltasSaldo,
        CancellationToken ct)
    {
        // Si se sale sin Commit, el Dispose de la transacción deshace todos los UPDATE ya ejecutados.
        using var tx = await _dbContext.Database.BeginTransactionAsync(ct);

        foreach (var mov in movimientos)
            await InsertarKardexAsync(userId, mov, ct);

        // Orden fijo de bloqueo: lotes concurrentes bloquean las filas en la misma secuencia y no se traban entre sí (deadlock).
        foreach (var delta in deltasStock.OrderBy(d => d.EnvaseId).ThenBy(d => d.SucursalId))
        {
            var resultadoStock = await AplicarDeltaStockAsync(delta, userId, ct);
            if (resultadoStock != ResultadoRegistroKardex.Registrado)
                return resultadoStock;
        }

        foreach (var delta in deltasSaldo.OrderBy(d => d.ClienteId).ThenBy(d => d.EnvaseId))
        {
            var resultadoSaldo = await AplicarDeltaSaldoAsync(delta, userId, ct);
            if (resultadoSaldo != ResultadoRegistroKardex.Registrado)
                return resultadoSaldo;
        }

        await _dbContext.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ResultadoRegistroKardex.Registrado;
    }

    private async Task InsertarKardexAsync(int userId,EnvaseKardex movimiento, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var movKardex = new Models.EnvaseKardex()
        {
            ClienteId = movimiento.ClienteId,
            EnvaseId = movimiento.EnvaseId,
            SucursalId = movimiento.SucursalId,
            TipoMovimientoId = movimiento.TipoMovimientoId,
            FechaMovimiento = movimiento.FechaMovimiento,
            Cantidad = movimiento.Cantidad,
            Observaciones = movimiento.Observaciones,
            CreatedDateUtc = ahoraUtc,
            CreateUserId = userId             
        };

        await _dbContext.EnvaseKardex.AddAsync(movKardex,ct);
    }

    private async Task<ResultadoRegistroKardex> AplicarDeltaStockAsync(DeltaStock deltaStock, int userId, CancellationToken ct)
    {
        var (envaseId, sucursalId, delta) = deltaStock;
        var ahoraUtc = AhoraUtc;
        var query = _dbContext.EnvaseStock
            .Where(s => s.EnvaseId == envaseId && s.SucursalId == sucursalId);

        // Si el delta resta, la condición entra en el mismo UPDATE: se evalúa con la fila bloqueada.
        if (delta < 0)
        {
            // Si resta, valida que haya stock suficiente.
            var minimo = -delta;
            query = query.Where(s => s.Stock >= minimo);
        }

        var filas = await query.ExecuteUpdateAsync(s => s
            .SetProperty(x => x.Stock, x => x.Stock + delta)
            .SetProperty(x => x.UpdatedDateUtc, ahoraUtc)
            .SetProperty(x => x.UpdatedUserId, userId), ct);

        if (filas > 0)
            return ResultadoRegistroKardex.Registrado;

        // 0 filas: o no hay fila, o no alcanzaba el stock.
        var existe = await _dbContext.EnvaseStock
            .AnyAsync(s => s.EnvaseId == envaseId && s.SucursalId == sucursalId, ct);

        if (existe)
            return ResultadoRegistroKardex.StockNegativo;

        if (delta < 0)
            return ResultadoRegistroKardex.StockInsuficiente;

        await _dbContext.EnvaseStock.AddAsync(new Models.EnvaseStock {
            EnvaseId = envaseId,
            SucursalId = sucursalId,
            Stock = delta,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc,
            UpdatedUserId = userId,
            UpdatedDateUtc = ahoraUtc
        }, ct);
        return ResultadoRegistroKardex.Registrado;
    }

    private async Task<ResultadoRegistroKardex> AplicarDeltaSaldoAsync(DeltaSaldo deltaSaldo, int userId, CancellationToken ct)
    {
        var (clienteId, envaseId, delta) = deltaSaldo;
        var ahoraUtc = AhoraUtc;
        var query = _dbContext.ClienteEnvaseSaldo
            .Where(s => s.ClienteId == clienteId && s.EnvaseId == envaseId);

        if (delta < 0)
        {
            var minimo = -delta;
            query = query.Where(s => s.CantidadPrestada >= minimo);
        }

        var filas = await query.ExecuteUpdateAsync(s => s
            .SetProperty(x => x.CantidadPrestada, x => x.CantidadPrestada + delta)
            .SetProperty(x => x.UpdatedDateUtc, ahoraUtc)
            .SetProperty(x => x.UpdatedUserId, userId), ct);

        if (filas > 0)
            return ResultadoRegistroKardex.Registrado;

        var existe = await _dbContext.ClienteEnvaseSaldo
            .AnyAsync(s => s.ClienteId == clienteId && s.EnvaseId == envaseId, ct);

        if (existe)
            return ResultadoRegistroKardex.SaldoClienteAFavor;

        if (delta < 0)
            return ResultadoRegistroKardex.ClienteNoAdeuda;

        // Si no existe la fila y el delta es positivo, la crea.
        await _dbContext.ClienteEnvaseSaldo.AddAsync(new Models.ClienteEnvaseSaldo
        {
            ClienteId = clienteId,
            EnvaseId = envaseId,
            CantidadPrestada = delta,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc,
            UpdatedUserId = userId,
            UpdatedDateUtc = ahoraUtc
        }, ct);

        return ResultadoRegistroKardex.Registrado;
    }
}
