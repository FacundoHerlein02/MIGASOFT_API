using System.Linq.Expressions;
using BizCore.Results;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCCuentasCorrientes.Repository;

public class ClienteCuentaCorrienteRepository(AppDbContext dbContext, TimeProvider timeProvider)
    : IClienteCuentaCorrienteRepository
{
    private const string IndiceUnicoClienteMoneda = "UX_ClienteCuentaCorriente_Cliente_Moneda";
    private const int SqlClaveDuplicada = 2601;
    private const int SqlRestriccionUnicaViolada = 2627;

    // Proyección compartida por el detalle, la lista por cliente y la búsqueda.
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

        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsCuentaDuplicada(ex))
        {
            // La fila fallida no debe quedar pendiente en el contexto compartido del request.
            dbContext.Entry(model).State = EntityState.Detached;
            return Result<ClienteCuentaCorriente>.Failure(Errors.CuentasCorrientes.CuentaDuplicada);
        }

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

            // Solo lo editable. Moneda y titular no se tocan nunca.
            row.LimiteCredito = cuenta.LimiteCredito;
            row.Observaciones = cuenta.Observaciones;
            row.Activo = cuenta.Activo;

            // La auditoría cambia siempre: así el UPDATE sale siempre y SQL chequea la versión,
            // aunque la UI haya mandado los mismos datos.
            row.UpdatedUserId = userId;
            row.UpdatedDateUtc = ahoraUtc;
        }

        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure(Errors.Generales.RegistroModificado);
        }

        return Result.Success();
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

        await dbContext.ClienteCuentaCorrienteAutorizado
            .Where(a => a.ClienteCuentaCorrienteId == cuentaId && !a.IsDeleted)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.IsDeleted, true)
                .SetProperty(a => a.DeletedUserId, userId)
                .SetProperty(a => a.DeletedDateUtc, ahoraUtc), ct);

        return Result.Success();
    }

    public async Task SoftDeleteByClienteAsync(int userId, int clienteId, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        var cuentasDelCliente = dbContext.ClienteCuentaCorriente
            .Where(cc => cc.ClienteId == clienteId && !cc.IsDeleted)
            .Select(cc => cc.Id);

        // Primero los autorizados (consultan las cuentas, que todavía no están borradas).
        await dbContext.ClienteCuentaCorrienteAutorizado
            .Where(a => !a.IsDeleted && (a.ClienteId == clienteId || cuentasDelCliente.Contains(a.ClienteCuentaCorrienteId)))
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.IsDeleted, true)
                .SetProperty(a => a.DeletedUserId, userId)
                .SetProperty(a => a.DeletedDateUtc, ahoraUtc), ct);

        await dbContext.ClienteCuentaCorriente
            .Where(cc => cc.ClienteId == clienteId && !cc.IsDeleted)
            .ExecuteUpdateAsync(s => s
                .SetProperty(cc => cc.IsDeleted, true)
                .SetProperty(cc => cc.DeletedUserId, userId)
                .SetProperty(cc => cc.DeletedDateUtc, ahoraUtc), ct);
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

    private static bool EsCuentaDuplicada(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: SqlClaveDuplicada or SqlRestriccionUnicaViolada } sql
        && sql.Message.Contains(IndiceUnicoClienteMoneda);
}
