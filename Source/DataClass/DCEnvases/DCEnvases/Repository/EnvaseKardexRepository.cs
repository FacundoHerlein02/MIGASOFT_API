using BizCore.Results;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using DCCore;
using DCCore.Models;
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

        public async Task<IEnumerable<EnvaseKardex>> GetByClienteAsync(int idCliente, CancellationToken ct)
        {
            var response=
             await _dbContext.EnvasesKardex.Where(e => e.IdCliente == idCliente)
                                            .Select(e => new EnvaseKardex
                                            {
                                                Id = e.Id,
                                                IdCliente = e.IdCliente,
                                                IdEnvase = e.IdEnvase,
                                                IdSucursal = e.IdSucursal,
                                                IdTipoMovimiento = e.IdTipoMovimiento,
                                                FechaMovimiento = e.FechaMovimiento,
                                                Cantidad = e.Cantidad,
                                                Observaciones = e.Observaciones
                                            }).ToListAsync(ct);           

            return response;
        }

        public async Task<Result<EnvaseKardex>> GetByIdAsync(int id, CancellationToken ct)
        {
            var model = await _dbContext.EnvasesKardex.FindAsync(id, ct);

            if (model is null)
                return Result<EnvaseKardex>.Failure(Errors.Envases.MovimientoNoEncontrado(id));

            return Result<EnvaseKardex>.Success(new EnvaseKardex {
                Id = model.Id,
                IdCliente = model.IdCliente,
                IdEnvase = model.IdEnvase,
                IdSucursal = model.IdSucursal,
                IdTipoMovimiento = model.IdTipoMovimiento,
                FechaMovimiento = model.FechaMovimiento,
                Cantidad = model.Cantidad,
                Observaciones = model.Observaciones
            });
        }

        public async Task<IEnumerable<EnvaseKardexMovimientosQueryResult>> GetAllMovimientosKardexAsync(int idCliente, CancellationToken ct)
        {
            var query = _dbContext.EnvasesKardex
                .Include(x => x.TipoMov)
                .Include(x => x.Cliente)
                .Include(x => x.Sucursal)
                .Include(x => x.Envase)
                .AsQueryable();

            if (idCliente > 0)
                query = query.Where(x => x.IdCliente == idCliente);

            return await query
                .OrderBy(x => x.FechaMovimiento)
                .ThenBy(x => x.Sucursal)
                .ThenBy(x => x.Cliente)
                .Select(x => new EnvaseKardexMovimientosQueryResult
                {
                    Id = x.Id,
                    FechaMovimiento= x.FechaMovimiento,
                    IdCliente = x.IdCliente,
                    RazonSocial= x.Cliente.RazonSocial,
                    CUIT=x.Cliente.CUIT,
                    IdSucursal = x.IdSucursal,
                    Sucursal=x.Sucursal.Descripcion, 
                    IdTipoMovimiento=x.TipoMov.Id,
                    Movimiento=x.TipoMov.Descripcion,
                    IdEnvase = x.IdEnvase,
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

            if (lista.Any(m => !EsImpactoValido(impactoPorTipo, m.IdTipoMovimiento)))
                return Result.Failure(Errors.Envases.TipoMovimientoImpactoInvalido);
          
            using var tx = await _dbContext.Database.BeginTransactionAsync(ct);

            foreach (var mov in lista)
                await InsertarKardexAsync(userId, mov, ct);      
            
            //UPDATE atomico por envase/sucursal
            var gruposStock = lista
                .GroupBy(m => (m.IdEnvase, m.IdSucursal))
                .OrderBy(g => g.Key.IdEnvase)
                .ThenBy(g => g.Key.IdSucursal);

            foreach (var grupo in gruposStock)
            {
                var delta = grupo.Sum(m =>
                    impactoPorTipo[m.IdTipoMovimiento] == 'S' ? m.Cantidad : -m.Cantidad);

                var resultadoStock = await AplicarDeltaStockAsync(grupo.Key.IdEnvase, grupo.Key.IdSucursal, delta, userId, ct);
                if (!resultadoStock.IsSuccess)
                    return resultadoStock;
            }

            //UPDATE atomico por cliente/envase (los ajustes no tocan saldo)
            var gruposSaldo = lista
                .Where(m => m.IdCliente is > 0)
                .GroupBy(m => (IdCliente: m.IdCliente!.Value, m.IdEnvase))
                .OrderBy(g => g.Key.IdCliente)
                .ThenBy(g => g.Key.IdEnvase);

            foreach (var grupo in gruposSaldo)
            {
                var delta = grupo.Sum(m =>
                    impactoPorTipo[m.IdTipoMovimiento] == 'R' ? m.Cantidad : -m.Cantidad);

                var resultadoSaldo = await AplicarDeltaSaldoAsync(grupo.Key.IdCliente, grupo.Key.IdEnvase, delta, userId, ct);
                if (!resultadoSaldo.IsSuccess)
                    return resultadoSaldo;
            }          

            await _dbContext.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Result.Success();
        }

        private static bool EsImpactoValido(IReadOnlyDictionary<char, char> impactoPorTipo, char idTipoMovimiento) =>
            impactoPorTipo.TryGetValue(idTipoMovimiento, out var impacto)
            && impacto is 'S' or 'R';
        private async Task InsertarKardexAsync(int userId,EnvaseKardex movimiento, CancellationToken ct)
        {
            var ahoraUtc = AhoraUtc;
            var movKardex = new EnvaseKardexModel()
            {
                IdCliente = movimiento.IdCliente,
                IdEnvase = movimiento.IdEnvase,
                IdSucursal = movimiento.IdSucursal,
                IdTipoMovimiento = movimiento.IdTipoMovimiento,
                FechaMovimiento = movimiento.FechaMovimiento,
                Cantidad = movimiento.Cantidad,
                Observaciones = movimiento.Observaciones,
                CreatedDateUtc = ahoraUtc,
                CreateUserId = userId,
                UpdatedDateUtc = ahoraUtc,
                UpdatedUserId = userId
            };

            await _dbContext.EnvasesKardex.AddAsync(movKardex,ct);
        }

        private async Task<Dictionary<char, char>> CargarImpactosAsync(List<EnvaseKardex> movimientos, CancellationToken ct)
        {
            //extrae los ID de tipo movimiento
            var idsTipos = movimientos.Select(m => m.IdTipoMovimiento).Distinct().ToList();

            //Busca como impactan en el stock los movimientos
            var impactos = await _dbContext.EnvasesKardexTiposMovs
                //Contains es como IN de SQL
                .Where(t => idsTipos.Contains(t.Id))
                .Select(t => new { t.Id, t.Impacto })
                .ToListAsync(ct);

            return impactos.ToDictionary(t => t.Id, t => t.Impacto);
        }         

        private async Task<Result> AplicarDeltaStockAsync(int idEnvase, int idSucursal, int delta, int userId, CancellationToken ct)
        {
            var ahoraUtc = AhoraUtc;
            var query = _dbContext.EnvasesStock
                .Where(s => s.IdEnvase == idEnvase && s.IdSucursal == idSucursal);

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
            var existe = await _dbContext.EnvasesStock
                .AnyAsync(s => s.IdEnvase == idEnvase && s.IdSucursal == idSucursal, ct);

            if (existe)
                return Result.Failure(Errors.Envases.StockNegativo);

            if (delta < 0)
                return Result.Failure(Errors.Envases.StockInsuficiente);

            await _dbContext.EnvasesStock.AddAsync(new EnvaseStockModel {
                IdEnvase = idEnvase,
                IdSucursal = idSucursal,
                Stock = delta,
                CreateUserId = userId,
                CreatedDateUtc = ahoraUtc,
                UpdatedUserId = userId,
                UpdatedDateUtc = ahoraUtc
            }, ct);
            return Result.Success();
        }

        private async Task<Result> AplicarDeltaSaldoAsync(int idCliente, int idEnvase, int delta, int userId, CancellationToken ct)
        {
            var ahoraUtc = AhoraUtc;
            var query = _dbContext.ClientesEnvasesSaldos
                .Where(s => s.IdCliente == idCliente && s.IdEnvase == idEnvase);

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

            var existe = await _dbContext.ClientesEnvasesSaldos
                .AnyAsync(s => s.IdCliente == idCliente && s.IdEnvase == idEnvase, ct);

            if (existe)
                return Result.Failure(Errors.Envases.SaldoClienteAFavor);            

            if (delta < 0)
                return Result.Failure(Errors.Envases.ClienteNoAdeuda);            

            //Si no existe y es positivo crea el movimiento
            await _dbContext.ClientesEnvasesSaldos.AddAsync(new ClienteEnvaseSaldoModel
            {
                IdCliente = idCliente,
                IdEnvase = idEnvase,
                CantidadPrestada = delta,
                UpdatedUserId = userId,
                UpdatedDateUtc = ahoraUtc
            }, ct);

            return Result.Success();
        }       
    }
}
