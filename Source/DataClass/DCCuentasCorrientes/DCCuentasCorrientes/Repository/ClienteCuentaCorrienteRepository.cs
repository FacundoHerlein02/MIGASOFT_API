using System.Linq.Expressions;
using BizCore.Results;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;
using DCCore.Persistence;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCCuentasCorrientes.Repository;

public class ClienteCuentaCorrienteRepository(AppDbContext dbContext, TimeProvider timeProvider)
    : IClienteCuentaCorrienteRepository
{
    private static readonly Dictionary<string, AppError> ErroresPorIndice = new()
    {
        ["UX_ClienteCuentaCorriente_Cliente_Moneda"] = Errors.CuentasCorrientes.CuentaDuplicada
    };

    // Proyección compartida por el detalle, la lista por cliente y la búsqueda. La deuda se calcula como la de
    // AutorizadoCuentaCorrienteRepository, pero con los comprobantes de toda la cuenta, sin importar quién compró.
    private static readonly Expression<Func<Models.ClienteCuentaCorriente, CuentaCorrienteDetalle>> ProyeccionDetalle =
        cc => new CuentaCorrienteDetalle(
            cc.Id,
            cc.ClienteId,
            cc.Cliente.Codigo,
            cc.Cliente.RazonSocial,
            cc.Cliente.CUIT,
            cc.MonedaId,
            cc.Moneda.Codigo,
            cc.Moneda.Descripcion,
            cc.LimiteCredito,
            cc.Observaciones,
            cc.Activo,
            cc.Comprobante
                .Where(c => !c.IdNavigation.Anulado)
                .SelectMany(c => c.ComprobanteVencimiento)
                .Select(v => v.Importe - v.Imputacion.Where(i => !i.Anulado).Sum(i => i.Importe))
                .Where(saldo => saldo > 0)
                .Sum(),
            cc.RowVersion);

    public async Task<Result<ClienteCuentaCorriente>> AddAsync(
        int userId, ClienteCuentaCorriente cuentaCorriente, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        var model = new Models.ClienteCuentaCorriente
        {
            ClienteId = cuentaCorriente.ClienteId,
            MonedaId = cuentaCorriente.MonedaId,
            LimiteCredito = cuentaCorriente.LimiteCredito,
            Observaciones = cuentaCorriente.Observaciones,
            Activo = cuentaCorriente.Activo,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc
        };

        dbContext.ClienteCuentaCorriente.Add(model);

        if (await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error)
            return Result<ClienteCuentaCorriente>.Failure(error);

        cuentaCorriente.Id = model.Id;
        cuentaCorriente.CreateUserId = userId;
        cuentaCorriente.CreatedDateUtc = ahoraUtc;
        cuentaCorriente.RowVersion = model.RowVersion;
        return Result<ClienteCuentaCorriente>.Success(cuentaCorriente);
    }

    public async Task<Result> UpdateAsync(int userId, IReadOnlyList<ClienteCuentaCorriente> cuentas, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;
        var ids = cuentas.Select(c => c.Id).ToList();

        var rows = await dbContext.ClienteCuentaCorriente
            .Where(cc => ids.Contains(cc.Id) && !cc.IsDeleted)
            .ToDictionaryAsync(cc => cc.Id, ct);

        foreach (var cuenta in cuentas)
        {
            // El caso de uso ya validó que exista: si falta, alguien la borró en el medio.
            if (!rows.TryGetValue(cuenta.Id, out var row))
                return Result.Failure(Errors.Generales.RegistroModificado);

            // La fila se leyó recién: EF tiene que comparar contra la versión que vio la UI.
            dbContext.Entry(row).Property(cc => cc.RowVersion).OriginalValue = cuenta.RowVersion;

            // Se compara con la fila recién leída. Si alguien la cambió en el medio, la versión no coincide y no se guarda nada.
            if (row.LimiteCredito != cuenta.LimiteCredito)
                dbContext.ClienteCuentaCorrienteLimiteCambio.Add(new Models.ClienteCuentaCorrienteLimiteCambio
                {
                    ClienteCuentaCorrienteId = cuenta.Id,
                    LimiteAnterior = row.LimiteCredito,
                    LimiteNuevo = cuenta.LimiteCredito,
                    CreateUserId = userId,
                    CreatedDateUtc = ahoraUtc
                });

            // Solo lo editable. Moneda y titular no se tocan nunca.
            row.LimiteCredito = cuenta.LimiteCredito;
            row.Observaciones = cuenta.Observaciones;
            row.Activo = cuenta.Activo;

            // La auditoría cambia siempre: así el UPDATE sale siempre y SQL chequea la versión,
            // aunque la UI haya mandado los mismos datos.
            row.UpdatedUserId = userId;
            row.UpdatedDateUtc = ahoraUtc;
        }

        return await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error ? Result.Failure(error) : Result.Success();
    }

    /// <summary>
    /// ExecuteUpdate NO chequea el token de concurrencia: la versión va a mano en el Where,
    /// y 0 filas afectadas significa que otro usuario la modificó o la borró.
    /// </summary>
    public async Task<Result> SoftDeleteAsync(int userId, int cuentaId, byte[] rowVersion, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        var filas = await dbContext.ClienteCuentaCorriente
            .Where(cc => cc.Id == cuentaId && !cc.IsDeleted && cc.RowVersion == rowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(cc => cc.IsDeleted, true)
                .SetProperty(cc => cc.DeletedUserId, userId)
                .SetProperty(cc => cc.DeletedDateUtc, ahoraUtc), ct);

        if (filas == 0)
            return Result.Failure(Errors.Generales.RegistroModificado);

        await DesvincularAsync(userId, a => a.ClienteCuentaCorrienteId == cuentaId, ahoraUtc, ct);
        return Result.Success();
    }

    public async Task SoftDeleteByClienteAsync(int userId, int clienteId, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        await DesvincularAsync(userId,
            a => a.ClienteId == clienteId || a.ClienteCuentaCorriente.ClienteId == clienteId, ahoraUtc, ct);

        // De a una por Id, como los autorizados: ver DesvincularAsync.
        var cuentas = await dbContext.ClienteCuentaCorriente
            .Where(cc => cc.ClienteId == clienteId && !cc.IsDeleted)
            .OrderBy(cc => cc.Id)
            .Select(cc => cc.Id)
            .ToListAsync(ct);

        foreach (var id in cuentas)
            await dbContext.ClienteCuentaCorriente
                .Where(cc => cc.Id == id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(cc => cc.IsDeleted, true)
                    .SetProperty(cc => cc.DeletedUserId, userId)
                    .SetProperty(cc => cc.DeletedDateUtc, ahoraUtc), ct);
    }

    /// <summary>
    /// Baja de autorizados, de a uno por Id. Un UPDATE que los busque por la cuenta o el cliente recorre la tabla cuando es chica
    /// y espera las filas que tomaron otras bajas: dos a la vez se esperarían entre sí (deadlock). Son pocas filas.
    /// </summary>
    private async Task DesvincularAsync(
        int userId, Expression<Func<Models.ClienteCuentaCorrienteAutorizado, bool>> cuales, DateTime ahoraUtc, CancellationToken ct)
    {
        var ids = await dbContext.ClienteCuentaCorrienteAutorizado
            .Where(a => !a.IsDeleted)
            .Where(cuales)
            .OrderBy(a => a.Id)
            .Select(a => a.Id)
            .ToListAsync(ct);

        foreach (var id in ids)
            await dbContext.ClienteCuentaCorrienteAutorizado
                .Where(a => a.Id == id && !a.IsDeleted)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.IsDeleted, true)
                    .SetProperty(a => a.DeletedUserId, userId)
                    .SetProperty(a => a.DeletedDateUtc, ahoraUtc), ct);
    }

    public Task BloquearAsync(int cuentaId, CancellationToken ct) => BloquearAsync([cuentaId], ct);

    public async Task BloquearDeClienteAsync(int clienteId, CancellationToken ct)
    {
        var ids = await dbContext.ClienteCuentaCorriente
            .Where(cc => !cc.IsDeleted && (cc.ClienteId == clienteId
                || cc.ClienteCuentaCorrienteAutorizado.Any(a => a.ClienteId == clienteId && !a.IsDeleted)))
            .Select(cc => cc.Id)
            .ToListAsync(ct);

        await BloquearAsync(ids, ct);
    }

    // La base usa READ_COMMITTED_SNAPSHOT: sin la marca, leer no bloquea. UPDLOCK alcanza porque todos toman la misma marca o
    // modifican la fila. De a una por Id: con varias en una sola consulta, SQL recorre la tabla y espera también cuentas ajenas.
    // En orden: dos que bloquean varias cuentas las piden en la misma secuencia y no se traban.
    private async Task BloquearAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        // Sin transacción, el bloqueo se soltaría al terminar la consulta y no protegería nada.
        if (dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Una cuenta corriente se bloquea siempre dentro de una transacción.");

        foreach (var id in ids.Order())
            await dbContext.ClienteCuentaCorriente
                .FromSql($"SELECT * FROM ClienteCuentaCorriente WITH (UPDLOCK, ROWLOCK) WHERE Id = {id}")
                .Select(cc => cc.Id)
                .ToListAsync(ct);
    }

    public async Task<Result<CuentaCorrienteDetalle>> GetDetalleAsync(int cuentaId, CancellationToken ct)
    {
        var detalle = await dbContext.ClienteCuentaCorriente
            .Where(cc => cc.Id == cuentaId && !cc.IsDeleted)
            .Select(ProyeccionDetalle)
            .FirstOrDefaultAsync(ct);

        return detalle is null
            ? Result<CuentaCorrienteDetalle>.Failure(Errors.CuentasCorrientes.NoEncontrada)
            : Result<CuentaCorrienteDetalle>.Success(detalle);
    }

    public async Task<IReadOnlyList<CuentaCorrienteDetalle>> GetByClienteAsync(int clienteId, CancellationToken ct) =>
        await dbContext.ClienteCuentaCorriente
            .Where(cc => cc.ClienteId == clienteId && !cc.IsDeleted)
            .OrderBy(cc => cc.Moneda.Codigo)
            .Select(ProyeccionDetalle)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CuentaCorrienteDetalle>> BrowseAsync(
        string texto, int? monedaId, int limite, CancellationToken ct) =>
        await dbContext.ClienteCuentaCorriente
            .Where(cc => !cc.IsDeleted && !cc.Cliente.IsDeleted
                && (monedaId == null || cc.MonedaId == monedaId)
                && (cc.Cliente.Codigo.Contains(texto)
                    || cc.Cliente.RazonSocial.Contains(texto)
                    || cc.Cliente.CUIT.Contains(texto)))
            .OrderBy(cc => cc.Cliente.RazonSocial).ThenBy(cc => cc.Moneda.Codigo)
            .Take(limite)
            .Select(ProyeccionDetalle)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ClienteSinCuenta>> BuscarClientesSinCuentaAsync(
        int monedaId, string texto, int limite, CancellationToken ct) =>
        await dbContext.Cliente
            .Where(c => !c.IsDeleted && !c.EsConsumidorFinal
                && !c.ClienteCuentaCorriente.Any(cc => cc.MonedaId == monedaId && !cc.IsDeleted)
                && (c.Codigo.Contains(texto) || c.RazonSocial.Contains(texto) || c.CUIT.Contains(texto)))
            .OrderBy(c => c.RazonSocial)
            .Take(limite)
            .Select(c => new ClienteSinCuenta(c.Id, c.Codigo, c.RazonSocial, c.CUIT))
            .ToListAsync(ct);
}
