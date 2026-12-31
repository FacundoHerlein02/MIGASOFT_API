using System.Linq.Expressions;
using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;
using DCCore.Persistence;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCCatalogos.Repository;

public class PuntoVentaRepository(AppDbContext dbContext, TimeProvider timeProvider) : IPuntoVentaRepository
{
    private static readonly Dictionary<string, AppError> ErroresPorIndice = new()
    {
        ["UX_PuntoVenta_Numero"] = Errors.Catalogos.PuntoVentaNumeroEnUso
    };

    private static readonly Expression<Func<Models.PuntoVenta, PuntoVenta>> AEntidad = p => new PuntoVenta
    {
        Id = p.Id,
        Numero = p.Numero,
        Descripcion = p.Descripcion,
        Activo = p.Activo,
        RowVersion = p.RowVersion
    };

    private DateTime AhoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    private IQueryable<Models.PuntoVenta> SinBaja => dbContext.PuntoVenta.Where(p => !p.IsDeleted);

    // Los puntos de venta de una empresa son pocos: se traen completos, sin paginar.
    public async Task<IReadOnlyList<PuntoVenta>> GetAllAsync(bool incluirInactivos, CancellationToken ct) =>
        await SinBaja.Where(p => p.Activo || incluirInactivos).OrderBy(p => p.Numero).Select(AEntidad).ToListAsync(ct);

    public Task<Result<PuntoVenta>> GetByIdAsync(int id, CancellationToken ct) => BuscarAsync(SinBaja.Where(p => p.Id == id), ct);

    // XLOCK y no UPDLOCK: la emisión comparte la fila hasta su commit (ver DocumentoRepository) y UPDLOCK no la esperaría.
    public Task<Result<PuntoVenta>> GetByIdBloqueadoAsync(int id, CancellationToken ct) => BuscarAsync(
        dbContext.PuntoVenta
            .FromSql($"SELECT * FROM PuntoVenta WITH (XLOCK, ROWLOCK, HOLDLOCK) WHERE Id = {id}")
            .Where(p => !p.IsDeleted), ct);

    // Sin filtro de baja: ARCA no deja volver a usar el número de un punto de venta dado de baja.
    public Task<bool> ExisteNumeroAsync(short numero, int? excluirId, CancellationToken ct) =>
        dbContext.PuntoVenta.AnyAsync(p => p.Numero == numero && (excluirId == null || p.Id != excluirId), ct);

    public Task<bool> TieneNumeracionAsync(short numero, CancellationToken ct) =>
        dbContext.SecuenciaNumerica.AnyAsync(n => n.PuntoVenta == numero, ct);

    public Task<bool> LoUsanSucursalesAsync(int id, CancellationToken ct) =>
        dbContext.Sucursal.AnyAsync(s => s.PuntoVentaId == id && !s.IsDeleted, ct);

    public async Task<Result<PuntoVenta>> AddAsync(PuntoVenta puntoVenta, CancellationToken ct)
    {
        var row = new Models.PuntoVenta
        {
            Numero = puntoVenta.Numero,
            Descripcion = puntoVenta.Descripcion,
            Activo = puntoVenta.Activo,
            CreateUserId = puntoVenta.CreateUserId,
            CreatedDateUtc = AhoraUtc
        };

        dbContext.PuntoVenta.Add(row);
        return await GuardarAsync(row, ct);
    }

    public async Task<Result<PuntoVenta>> UpdateAsync(PuntoVenta puntoVenta, CancellationToken ct)
    {
        var row = await SinBaja.FirstOrDefaultAsync(p => p.Id == puntoVenta.Id, ct);
        if (row is null)
            return Result<PuntoVenta>.Failure(Errors.Catalogos.PuntoVentaNoEncontrado);

        // La fila se leyó recién: EF tiene que comparar contra la versión que vio quien edita.
        dbContext.Entry(row).Property(p => p.RowVersion).OriginalValue = puntoVenta.RowVersion;

        row.Numero = puntoVenta.Numero;
        row.Descripcion = puntoVenta.Descripcion;
        row.Activo = puntoVenta.Activo;
        row.UpdatedUserId = puntoVenta.UpdatedUserId;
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

    private static async Task<Result<PuntoVenta>> BuscarAsync(IQueryable<Models.PuntoVenta> consulta, CancellationToken ct) =>
        await consulta.Select(AEntidad).FirstOrDefaultAsync(ct) is { } puntoVenta
            ? Result<PuntoVenta>.Success(puntoVenta)
            : Result<PuntoVenta>.Failure(Errors.Catalogos.PuntoVentaNoEncontrado);

    private async Task<Result<PuntoVenta>> GuardarAsync(Models.PuntoVenta row, CancellationToken ct) =>
        await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error
            ? Result<PuntoVenta>.Failure(error)
            : Result<PuntoVenta>.Success(new PuntoVenta
            {
                Id = row.Id,
                Numero = row.Numero,
                Descripcion = row.Descripcion,
                Activo = row.Activo,
                RowVersion = row.RowVersion
            });
}
