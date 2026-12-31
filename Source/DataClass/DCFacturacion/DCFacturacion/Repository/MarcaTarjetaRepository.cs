using System.Linq.Expressions;
using BizCore.Results;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;
using DCCore.Persistence;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCFacturacion.Repository;

public class MarcaTarjetaRepository(AppDbContext dbContext, TimeProvider timeProvider) : IMarcaTarjetaRepository
{
    private static readonly Dictionary<string, AppError> ErroresPorIndice = new()
    {
        ["UX_MarcaTarjeta_Descripcion"] = Errors.Facturacion.MarcaTarjetaEnUso
    };

    private static readonly Expression<Func<Models.MarcaTarjeta, MarcaTarjeta>> AEntidad = m => new MarcaTarjeta
    {
        Id = m.Id,
        Descripcion = m.Descripcion,
        Activo = m.Activo,
        RowVersion = m.RowVersion
    };

    private static readonly Func<Models.MarcaTarjeta, MarcaTarjeta> Convertir = AEntidad.Compile();

    private DateTime AhoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    private IQueryable<Models.MarcaTarjeta> SinBaja => dbContext.MarcaTarjeta.Where(m => !m.IsDeleted);

    // Las marcas son pocas: se traen completas, sin paginar.
    public async Task<IReadOnlyList<MarcaTarjeta>> GetAllAsync(bool incluirInactivas, CancellationToken ct) =>
        await SinBaja.Where(m => m.Activo || incluirInactivas).OrderBy(m => m.Descripcion).Select(AEntidad).ToListAsync(ct);

    public async Task<Result<MarcaTarjeta>> GetByIdAsync(int id, CancellationToken ct) =>
        await SinBaja.Where(m => m.Id == id).Select(AEntidad).FirstOrDefaultAsync(ct) is { } marca
            ? Result<MarcaTarjeta>.Success(marca)
            : Result<MarcaTarjeta>.Failure(Errors.Facturacion.MarcaTarjetaNoEncontrada);

    public Task<bool> ExisteDescripcionAsync(string descripcion, int? excluirId, CancellationToken ct) =>
        SinBaja.AnyAsync(m => m.Descripcion == descripcion && (excluirId == null || m.Id != excluirId), ct);

    public Task<bool> TienePlanesAsync(int id, CancellationToken ct) =>
        dbContext.PlanFinanciacion.AnyAsync(p => p.MarcaTarjetaId == id && !p.IsDeleted, ct);

    public async Task<Result<MarcaTarjeta>> AddAsync(MarcaTarjeta marca, CancellationToken ct)
    {
        var row = new Models.MarcaTarjeta
        {
            Descripcion = marca.Descripcion,
            Activo = marca.Activo,
            CreateUserId = marca.CreateUserId,
            CreatedDateUtc = AhoraUtc
        };

        dbContext.MarcaTarjeta.Add(row);
        return await GuardarAsync(row, ct);
    }

    public async Task<Result<MarcaTarjeta>> UpdateAsync(MarcaTarjeta marca, CancellationToken ct)
    {
        var row = await SinBaja.FirstOrDefaultAsync(m => m.Id == marca.Id, ct);
        if (row is null)
            return Result<MarcaTarjeta>.Failure(Errors.Facturacion.MarcaTarjetaNoEncontrada);

        // La fila se leyó recién: EF tiene que comparar contra la versión que vio quien edita.
        dbContext.Entry(row).Property(m => m.RowVersion).OriginalValue = marca.RowVersion;

        row.Descripcion = marca.Descripcion;
        row.Activo = marca.Activo;
        row.UpdatedUserId = marca.UpdatedUserId;
        row.UpdatedDateUtc = AhoraUtc;
        return await GuardarAsync(row, ct);
    }

    // ExecuteUpdate no chequea la versión: va a mano en el Where, y 0 filas significa que otro usuario la modificó.
    public async Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var filas = await SinBaja
            .Where(m => m.Id == id && m.RowVersion == rowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(m => m.IsDeleted, true)
                .SetProperty(m => m.DeletedUserId, userId)
                .SetProperty(m => m.DeletedDateUtc, ahoraUtc), ct);

        return filas == 0 ? Result.Failure(Errors.Generales.RegistroModificado) : Result.Success();
    }

    private async Task<Result<MarcaTarjeta>> GuardarAsync(Models.MarcaTarjeta row, CancellationToken ct) =>
        await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error
            ? Result<MarcaTarjeta>.Failure(error)
            : Result<MarcaTarjeta>.Success(Convertir(row));
}
