using System.Linq.Expressions;
using BizCore.Results;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;
using DCCore.Persistence;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCFacturacion.Repository;

public class PlanFinanciacionRepository(AppDbContext dbContext, TimeProvider timeProvider) : IPlanFinanciacionRepository
{
    private static readonly Dictionary<string, AppError> ErroresPorIndice = new()
    {
        ["UX_PlanFinanciacion_Descripcion"] = Errors.Facturacion.PlanDescripcionEnUso,
        ["UX_PlanFinanciacion_CuentaCorriente"] = Errors.Facturacion.PlanCuotasEnUso
    };

    private static readonly Expression<Func<Models.PlanFinanciacion, PlanFinanciacion>> AEntidad = p => new PlanFinanciacion
    {
        Id = p.Id,
        Descripcion = p.Descripcion,
        MarcaTarjetaId = p.MarcaTarjetaId,
        CantidadCuotas = p.CantidadCuotas,
        Coeficiente = p.Coeficiente,
        MesesPrimerVencimiento = p.MesesPrimerVencimiento,
        MesesEntreVencimientos = p.MesesEntreVencimientos,
        Activo = p.Activo,
        RowVersion = p.RowVersion
    };

    private static readonly Func<Models.PlanFinanciacion, PlanFinanciacion> Convertir = AEntidad.Compile();

    private DateTime AhoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    private IQueryable<Models.PlanFinanciacion> SinBaja => dbContext.PlanFinanciacion.Where(p => !p.IsDeleted);

    // Los planes de una empresa son pocos: se traen completos, sin paginar. Los propios no tienen marca y van primero.
    public async Task<IReadOnlyList<PlanFinanciacion>> GetAllAsync(bool incluirInactivos, CancellationToken ct) =>
        await SinBaja
            .Where(p => incluirInactivos
                || (p.Activo && (p.MarcaTarjeta == null || (p.MarcaTarjeta.Activo && !p.MarcaTarjeta.IsDeleted))))
            .OrderBy(p => p.MarcaTarjeta!.Descripcion).ThenBy(p => p.CantidadCuotas).ThenBy(p => p.Descripcion)
            .Select(AEntidad)
            .ToListAsync(ct);

    public async Task<Result<PlanFinanciacion>> GetByIdAsync(int id, CancellationToken ct) =>
        await SinBaja.Where(p => p.Id == id).Select(AEntidad).FirstOrDefaultAsync(ct) is { } plan
            ? Result<PlanFinanciacion>.Success(plan)
            : Result<PlanFinanciacion>.Failure(Errors.Facturacion.PlanNoEncontrado);

    public Task<bool> ExisteMarcaActivaAsync(int marcaTarjetaId, CancellationToken ct) =>
        dbContext.MarcaTarjeta.AnyAsync(m => m.Id == marcaTarjetaId && m.Activo && !m.IsDeleted, ct);

    public Task<bool> ExisteDescripcionAsync(string descripcion, int? excluirId, CancellationToken ct) =>
        SinBaja.AnyAsync(p => p.Descripcion == descripcion && (excluirId == null || p.Id != excluirId), ct);

    public Task<bool> ExistePropioConCuotasAsync(short cantidadCuotas, CancellationToken ct) =>
        SinBaja.AnyAsync(p => p.MarcaTarjetaId == null && p.CantidadCuotas == cantidadCuotas, ct);

    public async Task<Result<PlanFinanciacion>> AddAsync(PlanFinanciacion plan, CancellationToken ct)
    {
        var row = new Models.PlanFinanciacion
        {
            Descripcion = plan.Descripcion,
            MarcaTarjetaId = plan.MarcaTarjetaId,
            CantidadCuotas = plan.CantidadCuotas,
            Coeficiente = plan.Coeficiente,
            MesesPrimerVencimiento = plan.MesesPrimerVencimiento,
            MesesEntreVencimientos = plan.MesesEntreVencimientos,
            Activo = plan.Activo,
            CreateUserId = plan.CreateUserId,
            CreatedDateUtc = AhoraUtc
        };

        dbContext.PlanFinanciacion.Add(row);
        return await GuardarAsync(row, ct);
    }

    public async Task<Result<PlanFinanciacion>> UpdateAsync(
        int userId, int id, string descripcion, bool activo, byte[] rowVersion, CancellationToken ct)
    {
        var row = await SinBaja.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (row is null)
            return Result<PlanFinanciacion>.Failure(Errors.Facturacion.PlanNoEncontrado);

        // La fila se leyó recién: EF tiene que comparar contra la versión que vio quien edita.
        dbContext.Entry(row).Property(p => p.RowVersion).OriginalValue = rowVersion;

        row.Descripcion = descripcion;
        row.Activo = activo;
        row.UpdatedUserId = userId;
        row.UpdatedDateUtc = AhoraUtc;
        return await GuardarAsync(row, ct);
    }

    // ExecuteUpdate no chequea la versión: va a mano en el Where, y 0 filas significa que otro usuario lo modificó.
    public async Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var filas = await SinBaja
            .Where(p => p.Id == id && p.RowVersion == rowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.IsDeleted, true)
                .SetProperty(p => p.DeletedUserId, userId)
                .SetProperty(p => p.DeletedDateUtc, ahoraUtc), ct);

        return filas == 0 ? Result.Failure(Errors.Generales.RegistroModificado) : Result.Success();
    }

    private async Task<Result<PlanFinanciacion>> GuardarAsync(Models.PlanFinanciacion row, CancellationToken ct) =>
        await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error
            ? Result<PlanFinanciacion>.Failure(error)
            : Result<PlanFinanciacion>.Success(Convertir(row));
}
