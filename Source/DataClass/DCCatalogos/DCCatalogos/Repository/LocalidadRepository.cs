using System.Linq.Expressions;
using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;
using DCCore.Persistence;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCCatalogos.Repository;

public class LocalidadRepository(AppDbContext dbContext, TimeProvider timeProvider) : ILocalidadRepository
{
    private static readonly Dictionary<string, AppError> ErroresPorIndice = new()
    {
        ["UX_Localidad_Provincia_Nombre"] = Errors.Catalogos.LocalidadDuplicada
    };

    private static readonly Expression<Func<Models.Localidad, Localidad>> AEntidad = l => new Localidad
    {
        Id = l.Id,
        ProvinciaId = l.ProvinciaId,
        Nombre = l.Nombre,
        Activo = l.Activo,
        RowVersion = l.RowVersion
    };

    private DateTime AhoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    private IQueryable<Models.Localidad> SinBaja => dbContext.Localidad.Where(l => !l.IsDeleted);

    // Las carga el usuario a mano y se piden de a una provincia: la lista es corta y no se pagina.
    public async Task<IReadOnlyList<Localidad>> GetByProvinciaAsync(int provinciaId, bool incluirInactivas, CancellationToken ct) =>
        await SinBaja
            .Where(l => l.ProvinciaId == provinciaId && (l.Activo || incluirInactivas))
            .OrderBy(l => l.Nombre)
            .Select(AEntidad)
            .ToListAsync(ct);

    public async Task<Result<Localidad>> GetByIdAsync(int id, CancellationToken ct)
    {
        var localidad = await SinBaja
            .Where(l => l.Id == id)
            .Select(AEntidad)
            .FirstOrDefaultAsync(ct);

        return localidad is null
            ? Result<Localidad>.Failure(Errors.Catalogos.LocalidadNoEncontrada)
            : Result<Localidad>.Success(localidad);
    }

    public Task<bool> ExisteProvinciaAsync(int provinciaId, CancellationToken ct) =>
        dbContext.Provincia.AnyAsync(p => p.Id == provinciaId && !p.IsDeleted, ct);

    // La columna es CI_AI: la comparación de SQL ya ignora tildes y mayúsculas, igual que el índice único.
    public Task<bool> ExisteNombreAsync(int provinciaId, string nombre, int? excluirId, CancellationToken ct) =>
        SinBaja.AnyAsync(l => l.ProvinciaId == provinciaId && l.Nombre == nombre && (excluirId == null || l.Id != excluirId), ct);

    public Task<bool> LaUsanClientesAsync(int id, CancellationToken ct) =>
        dbContext.ClienteDireccion.AnyAsync(d => d.LocalidadId == id && !d.IsDeleted && !d.Cliente.IsDeleted, ct);

    public async Task<Result<Localidad>> AddAsync(Localidad localidad, CancellationToken ct)
    {
        var row = new Models.Localidad
        {
            ProvinciaId = localidad.ProvinciaId,
            Nombre = localidad.Nombre,
            Activo = localidad.Activo,
            CreateUserId = localidad.CreateUserId,
            CreatedDateUtc = AhoraUtc
        };

        dbContext.Localidad.Add(row);
        return await GuardarAsync(row, ct);
    }

    public async Task<Result<Localidad>> UpdateAsync(Localidad localidad, CancellationToken ct)
    {
        var row = await SinBaja.FirstOrDefaultAsync(l => l.Id == localidad.Id, ct);
        if (row is null)
            return Result<Localidad>.Failure(Errors.Catalogos.LocalidadNoEncontrada);

        // La fila se leyó recién: EF tiene que comparar contra la versión que vio quien edita.
        dbContext.Entry(row).Property(l => l.RowVersion).OriginalValue = localidad.RowVersion;

        row.Nombre = localidad.Nombre;
        row.Activo = localidad.Activo;
        row.UpdatedUserId = localidad.UpdatedUserId;
        row.UpdatedDateUtc = AhoraUtc;
        return await GuardarAsync(row, ct);
    }

    // ExecuteUpdate no chequea la versión: va a mano en el Where, y 0 filas significa que otro usuario la modificó.
    public async Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        var filas = await SinBaja
            .Where(l => l.Id == id && l.RowVersion == rowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IsDeleted, true)
                .SetProperty(x => x.DeletedUserId, userId)
                .SetProperty(x => x.DeletedDateUtc, ahoraUtc), ct);

        return filas == 0 ? Result.Failure(Errors.Generales.RegistroModificado) : Result.Success();
    }

    private async Task<Result<Localidad>> GuardarAsync(Models.Localidad row, CancellationToken ct) =>
        await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error
            ? Result<Localidad>.Failure(error)
            : Result<Localidad>.Success(new Localidad
            {
                Id = row.Id,
                ProvinciaId = row.ProvinciaId,
                Nombre = row.Nombre,
                Activo = row.Activo,
                RowVersion = row.RowVersion
            });
}
