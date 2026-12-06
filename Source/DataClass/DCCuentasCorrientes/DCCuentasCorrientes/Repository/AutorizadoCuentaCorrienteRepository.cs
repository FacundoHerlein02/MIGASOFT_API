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

public class AutorizadoCuentaCorrienteRepository(AppDbContext dbContext, TimeProvider timeProvider)
    : IAutorizadoCuentaCorrienteRepository
{
    private const string IndiceUnicoCuentaCliente = "UX_ClienteCuentaCorrienteAutorizado_Cuenta_Cliente";
    private const int SqlClaveDuplicada = 2601;
    private const int SqlRestriccionUnicaViolada = 2627;

    // Proyección compartida por el detalle y la lista. La deuda es la del autorizado en esta cuenta: comprobantes
    // no anulados a su nombre, sumando de cada cuota lo que falta imputar (sin contar imputaciones anuladas).
    // La anulación es de la cabecera: Comprobante.IdNavigation es su Documento (mismo Id).
    // Sum sobre un conjunto vacío: EF lo traduce con COALESCE(..., 0).
    private static readonly Expression<Func<Models.ClienteCuentaCorrienteAutorizado, AutorizadoDetalle>> ProyeccionDetalle =
        a => new AutorizadoDetalle(
            a.Id,
            a.ClienteCuentaCorrienteId,
            a.ClienteId,
            a.Cliente.Codigo,
            a.Cliente.RazonSocial,
            a.Cliente.CUIT,
            a.Observaciones,
            a.Activo,
            a.ClienteCuentaCorriente.Comprobante
                .Where(c => c.ClienteId == a.ClienteId && !c.IdNavigation.Anulado)
                .SelectMany(c => c.ComprobanteVencimiento)
                .Select(v => v.Importe - v.Imputacion.Where(i => !i.Anulado).Sum(i => i.Importe))
                .Where(saldo => saldo > 0)
                .Sum(),
            a.RowVersion);

    public async Task<Result<ClienteCuentaCorrienteAutorizado>> AddAsync(
        int userId, ClienteCuentaCorrienteAutorizado autorizado, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        var model = new Models.ClienteCuentaCorrienteAutorizado
        {
            ClienteCuentaCorrienteId = autorizado.ClienteCuentaCorrienteId,
            ClienteId = autorizado.ClienteId,
            Observaciones = autorizado.Observaciones,
            Activo = autorizado.Activo,
            CreateUserId = userId,
            CreatedDateUtc = ahoraUtc
        };

        dbContext.ClienteCuentaCorrienteAutorizado.Add(model);

        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsAutorizadoDuplicado(ex))
        {
            // La fila fallida no debe quedar pendiente en el contexto compartido del request.
            dbContext.Entry(model).State = EntityState.Detached;
            return Result<ClienteCuentaCorrienteAutorizado>.Failure(Errors.CuentasCorrientes.AutorizadoDuplicado);
        }

        autorizado.Id = model.Id;
        autorizado.CreateUserId = userId;
        autorizado.CreatedDateUtc = ahoraUtc;
        autorizado.RowVersion = model.RowVersion;
        return Result<ClienteCuentaCorrienteAutorizado>.Success(autorizado);
    }

    /// <summary>
    /// ExecuteUpdate NO chequea el token de concurrencia: la versión va a mano en el Where,
    /// y 0 filas afectadas significa que otro usuario lo modificó o lo desvinculó.
    /// </summary>
    public async Task<Result> UpdateAsync(int userId, ClienteCuentaCorrienteAutorizado autorizado, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        // Solo lo editable: la cuenta y el cliente no cambian nunca.
        var filas = await dbContext.ClienteCuentaCorrienteAutorizado
            .Where(a => a.Id == autorizado.Id && !a.IsDeleted && a.RowVersion == autorizado.RowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.Observaciones, autorizado.Observaciones)
                .SetProperty(a => a.Activo, autorizado.Activo)
                .SetProperty(a => a.UpdatedUserId, userId)
                .SetProperty(a => a.UpdatedDateUtc, ahoraUtc), ct);

        return filas == 0 ? Result.Failure(Errors.Generales.RegistroModificado) : Result.Success();
    }

    /// <summary>Igual que UpdateAsync: la versión va en el Where y 0 filas afectadas es un choque.</summary>
    public async Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;

        var filas = await dbContext.ClienteCuentaCorrienteAutorizado
            .Where(a => a.Id == id && !a.IsDeleted && a.RowVersion == rowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.IsDeleted, true)
                .SetProperty(a => a.DeletedUserId, userId)
                .SetProperty(a => a.DeletedDateUtc, ahoraUtc), ct);

        return filas == 0 ? Result.Failure(Errors.Generales.RegistroModificado) : Result.Success();
    }

    public async Task<Result<AutorizadoDetalle>> GetDetalleAsync(int cuentaId, int id, CancellationToken ct)
    {
        var detalle = await Vigentes(cuentaId)
            .Where(a => a.Id == id)
            .Select(ProyeccionDetalle)
            .FirstOrDefaultAsync(ct);

        return detalle is null
            ? Result<AutorizadoDetalle>.Failure(Errors.CuentasCorrientes.AutorizadoNoEncontrado)
            : Result<AutorizadoDetalle>.Success(detalle);
    }

    public async Task<IReadOnlyList<AutorizadoDetalle>> GetByCuentaAsync(int cuentaId, CancellationToken ct) =>
        await Vigentes(cuentaId)
            .OrderBy(a => a.Cliente.RazonSocial)
            .Select(ProyeccionDetalle)
            .ToListAsync(ct);

    // Un autorizado existe solo dentro de su cuenta, y solo si ni él, ni la cuenta, ni el cliente están borrados.
    private IQueryable<Models.ClienteCuentaCorrienteAutorizado> Vigentes(int cuentaId) =>
        dbContext.ClienteCuentaCorrienteAutorizado
            .Where(a => a.ClienteCuentaCorrienteId == cuentaId && !a.IsDeleted
                && !a.ClienteCuentaCorriente.IsDeleted && !a.Cliente.IsDeleted);

    private static bool EsAutorizadoDuplicado(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: SqlClaveDuplicada or SqlRestriccionUnicaViolada } sql
        && sql.Message.Contains(IndiceUnicoCuentaCliente);
}
