using System.Linq.Expressions;
using BizCore.Results;
using BizListaPrecio.Entities;
using BizListaPrecio.Interfaces;
using DCCore.Persistence;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCListaPrecio.Repository;

public class ListaPrecioRepository(AppDbContext dbContext, TimeProvider timeProvider) : IListaPrecioRepository
{
    private static readonly Dictionary<string, AppError> ErroresPorIndice = new()
    {
        ["UX_ListaPrecio_Codigo"] = Errors.ListasPrecio.CodigoEnUso,
        ["UX_ListaPrecio_Moneda_Predeterminada"] = Errors.ListasPrecio.PredeterminadaEnUso
    };

    /// <summary>Proyección común de la fila a la entidad de negocio: la usan también las listas de un cliente.</summary>
    internal static readonly Expression<Func<Models.ListaPrecio, ListaPrecio>> AEntidad = l => new ListaPrecio
    {
        Id = l.Id,
        Codigo = l.Codigo,
        Descripcion = l.Descripcion,
        MonedaId = l.MonedaId,
        Activo = l.Activo,
        EsPredeterminada = l.EsPredeterminada,
        RowVersion = l.RowVersion
    };

    private DateTime AhoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    private IQueryable<Models.ListaPrecio> SinBaja => dbContext.ListaPrecio.Where(l => !l.IsDeleted);

    public async Task<IReadOnlyList<ListaPrecio>> GetAllAsync(bool incluirInactivas, CancellationToken ct) =>
        await SinBaja.Where(l => l.Activo || incluirInactivas).OrderBy(l => l.Codigo).Select(AEntidad).ToListAsync(ct);

    public async Task<Result<ListaPrecio>> GetByIdAsync(int id, CancellationToken ct) =>
        await SinBaja.Where(l => l.Id == id).Select(AEntidad).FirstOrDefaultAsync(ct) is { } lista
            ? Result<ListaPrecio>.Success(lista)
            : Result<ListaPrecio>.Failure(Errors.ListasPrecio.NoEncontrada);

    public Task<ListaPrecio?> GetPredeterminadaAsync(int monedaId, CancellationToken ct) =>
        SinBaja.Where(l => l.MonedaId == monedaId && l.EsPredeterminada).Select(AEntidad).FirstOrDefaultAsync(ct);

    public Task<bool> ExisteCodigoAsync(string codigo, int? excluirId, CancellationToken ct) =>
        SinBaja.AnyAsync(l => l.Codigo == codigo && (excluirId == null || l.Id != excluirId), ct);

    public Task<bool> ExisteMonedaAsync(int monedaId, CancellationToken ct) =>
        dbContext.Moneda.AnyAsync(m => m.Id == monedaId && m.Activo && !m.IsDeleted, ct);

    public Task<bool> TieneClientesAsync(int id, CancellationToken ct) =>
        dbContext.ClienteListaPrecio.AnyAsync(c => c.ListaPrecioId == id && !c.IsDeleted && !c.Cliente.IsDeleted, ct);

    public async Task QuitarPredeterminadaAsync(int userId, int monedaId, int? excluirId, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;
        await SinBaja
            .Where(l => l.MonedaId == monedaId && l.EsPredeterminada && (excluirId == null || l.Id != excluirId))
            .ExecuteUpdateAsync(s => s
                .SetProperty(l => l.EsPredeterminada, false)
                .SetProperty(l => l.UpdatedUserId, userId)
                .SetProperty(l => l.UpdatedDateUtc, ahoraUtc), ct);
    }

    public async Task<Result<ListaPrecio>> AddAsync(ListaPrecio lista, CancellationToken ct)
    {
        var row = new Models.ListaPrecio
        {
            Codigo = lista.Codigo,
            Descripcion = lista.Descripcion,
            MonedaId = lista.MonedaId,
            Activo = lista.Activo,
            EsPredeterminada = lista.EsPredeterminada,
            CreateUserId = lista.CreateUserId,
            CreatedDateUtc = AhoraUtc
        };

        dbContext.ListaPrecio.Add(row);
        return await GuardarAsync(row, ct);
    }

    // La moneda no se copia: no cambia después del alta.
    public async Task<Result<ListaPrecio>> UpdateAsync(ListaPrecio lista, CancellationToken ct)
    {
        var row = await SinBaja.FirstOrDefaultAsync(l => l.Id == lista.Id, ct);
        if (row is null)
            return Result<ListaPrecio>.Failure(Errors.ListasPrecio.NoEncontrada);

        // La fila se leyó recién: EF tiene que comparar contra la versión que vio quien edita.
        dbContext.Entry(row).Property(l => l.RowVersion).OriginalValue = lista.RowVersion;

        row.Codigo = lista.Codigo;
        row.Descripcion = lista.Descripcion;
        row.Activo = lista.Activo;
        row.EsPredeterminada = lista.EsPredeterminada;
        row.UpdatedUserId = lista.UpdatedUserId;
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
                .SetProperty(l => l.IsDeleted, true)
                .SetProperty(l => l.DeletedUserId, userId)
                .SetProperty(l => l.DeletedDateUtc, ahoraUtc), ct);

        return filas == 0 ? Result.Failure(Errors.Generales.RegistroModificado) : Result.Success();
    }

    private async Task<Result<ListaPrecio>> GuardarAsync(Models.ListaPrecio row, CancellationToken ct) =>
        await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error
            ? Result<ListaPrecio>.Failure(error)
            : Result<ListaPrecio>.Success(new ListaPrecio
            {
                Id = row.Id,
                Codigo = row.Codigo,
                Descripcion = row.Descripcion,
                MonedaId = row.MonedaId,
                Activo = row.Activo,
                EsPredeterminada = row.EsPredeterminada,
                RowVersion = row.RowVersion
            });
}
