using BizCore.Results;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using DCCore.Persistence.Generated;
using Models = DCCore.Persistence.Generated.Entities;
using Microsoft.EntityFrameworkCore;

namespace DCEnvases.Repository
{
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
            var model = await _dbContext.EnvaseKardex.FindAsync(id, ct);

            if (model is null)
                return Result<EnvaseKardex>.Failure(Errors.Envases.MovimientoNoEncontrado(id));

            return Result<EnvaseKardex>.Success(new EnvaseKardex {
                Id = model.Id,
                ClienteId = model.ClienteId,
                EnvaseId = model.EnvaseId,
                SucursalId = model.SucursalId,
                TipoMovimientoId = model.TipoMovimientoId,
                FechaMovimiento = model.FechaMovimiento,
                Cantidad = model.Cantidad,
                Observaciones = model.Observaciones
            });
        }

        public async Task<IEnumerable<EnvaseKardexMovimientosQueryResult>> GetAllMovimientosKardexAsync(int clienteId, CancellationToken ct)
        {
            var query = _dbContext.EnvaseKardex
                .Include(x => x.TipoMovimiento)
                .Include(x => x.Cliente)
                .Include(x => x.Sucursal)
                .Include(x => x.Envase)
                .AsQueryable();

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

        public async Task<Result> RegistrarMovimientoAsync(int userId, IEnumerable<EnvaseKardex> movimientos, CancellationToken ct)
        {
            var lista = movimientos.ToList();
         
            if (lista.Any(m => m is null))
                return Result.Failure(Errors.Generales.ArgumentoInvalido(
                    "La lista de movimientos contiene un elemento nulo."));

            var impactoPorTipo = await CargarImpactosAsync(lista, ct);

            if (lista.Any(m => !EsImpactoValido(impactoPorTipo, m.TipoMovimientoId)))
                return Result.Failure(Errors.Envases.TipoMovimientoImpactoInvalido);
          
            using var tx = await _dbContext.Database.BeginTransactionAsync(ct);

            foreach (var mov in lista)
                await InsertarKardexAsync(userId, mov, ct);      
            
            //UPDATE atomico por envase/sucursal
            var gruposStock = lista
                .GroupBy(m => (m.EnvaseId, m.SucursalId))
                .OrderBy(g => g.Key.EnvaseId)
                .ThenBy(g => g.Key.SucursalId);

            foreach (var grupo in gruposStock)
            {
                var delta = grupo.Sum(m =>
                    impactoPorTipo[m.TipoMovimientoId] == "S" ? m.Cantidad : -m.Cantidad);

                var resultadoStock = await AplicarDeltaStockAsync(grupo.Key.EnvaseId, grupo.Key.SucursalId, delta, userId, ct);
                if (!resultadoStock.IsSuccess)
                    return resultadoStock;
            }

            //UPDATE atomico por cliente/envase (los ajustes no tocan saldo)
            var gruposSaldo = lista
                .Where(m => m.ClienteId is > 0)
                .GroupBy(m => (IdCliente: m.ClienteId!.Value, m.EnvaseId))
                .OrderBy(g => g.Key.IdCliente)
                .ThenBy(g => g.Key.EnvaseId);

            foreach (var grupo in gruposSaldo)
            {
                var delta = grupo.Sum(m =>
                    impactoPorTipo[m.TipoMovimientoId] == "R" ? m.Cantidad : -m.Cantidad);

                var resultadoSaldo = await AplicarDeltaSaldoAsync(grupo.Key.IdCliente, grupo.Key.EnvaseId, delta, userId, ct);
                if (!resultadoSaldo.IsSuccess)
                    return resultadoSaldo;
            }          

            await _dbContext.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Result.Success();
        }

        private static bool EsImpactoValido(IReadOnlyDictionary<string, string> impactoPorTipo, string tipoMovimientoId) =>
            impactoPorTipo.TryGetValue(tipoMovimientoId, out var impacto)
            && impacto is "S" or "R";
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

        private async Task<Dictionary<string, string>> CargarImpactosAsync(List<EnvaseKardex> movimientos, CancellationToken ct)
        {
            //extrae los ID de tipo movimiento
            var idsTipos = movimientos.Select(m => m.TipoMovimientoId).Distinct().ToList();

            //Busca como impactan en el stock los movimientos
            var impactos = await _dbContext.EnvaseKardexTipoMov
                //Contains es como IN de SQL
                .Where(t => idsTipos.Contains(t.Id))
                .Select(t => new { t.Id, t.Impacto })
                .ToListAsync(ct);

            return impactos.ToDictionary(t => t.Id, t => t.Impacto);
        }         

        private async Task<Result> AplicarDeltaStockAsync(int envaseId, int sucursalId, int delta, int userId, CancellationToken ct)
        {
            var ahoraUtc = AhoraUtc;
            var query = _dbContext.EnvaseStock
                .Where(s => s.EnvaseId == envaseId && s.SucursalId == sucursalId);

            // Si el delta resta, la condición entra en el mismo UPDATE: se evalúa con la fila bloqueada.
            if (delta < 0)
            {
                // si resta valida q haya suficiente stock
                var minimo = -delta;
                query = query.Where(s => s.Stock >= minimo);
            }

            var filas = await query.ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Stock, x => x.Stock + delta)
                .SetProperty(x => x.UpdatedDateUtc, ahoraUtc)
                .SetProperty(x => x.UpdatedUserId, userId), ct);

            if (filas > 0)
                return Result.Success();

            // 0 filas: o no hay fila, o no alcanzaba el stock.
            var existe = await _dbContext.EnvaseStock
                .AnyAsync(s => s.EnvaseId == envaseId && s.SucursalId == sucursalId, ct);

            if (existe)
                return Result.Failure(Errors.Envases.StockNegativo);

            if (delta < 0)
                return Result.Failure(Errors.Envases.StockInsuficiente);

            await _dbContext.EnvaseStock.AddAsync(new Models.EnvaseStock {
                EnvaseId = envaseId,
                SucursalId = sucursalId,
                Stock = delta,
                CreateUserId = userId,
                CreatedDateUtc = ahoraUtc,
                UpdatedUserId = userId,
                UpdatedDateUtc = ahoraUtc
            }, ct);
            return Result.Success();
        }

        private async Task<Result> AplicarDeltaSaldoAsync(int clienteId, int envaseId, int delta, int userId, CancellationToken ct)
        {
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
                return Result.Success();

            var existe = await _dbContext.ClienteEnvaseSaldo
                .AnyAsync(s => s.ClienteId == clienteId && s.EnvaseId == envaseId, ct);

            if (existe)
                return Result.Failure(Errors.Envases.SaldoClienteAFavor);            

            if (delta < 0)
                return Result.Failure(Errors.Envases.ClienteNoAdeuda);            

            //Si no existe y es positivo crea el movimiento
            await _dbContext.ClienteEnvaseSaldo.AddAsync(new Models.ClienteEnvaseSaldo
            {
                ClienteId = clienteId,
                EnvaseId = envaseId,
                CantidadPrestada = delta,
                UpdatedUserId = userId,
                UpdatedDateUtc = ahoraUtc
            }, ct);

            return Result.Success();
        }       
    }
}
