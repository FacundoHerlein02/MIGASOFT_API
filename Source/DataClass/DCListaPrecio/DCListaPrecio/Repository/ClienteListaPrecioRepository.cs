using BizCore.Results;
using BizListaPrecio.Entities;
using BizListaPrecio.Interfaces;
using DCCore.Persistence;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCListaPrecio.Repository;

public class ClienteListaPrecioRepository(AppDbContext dbContext, TimeProvider timeProvider) : IClienteListaPrecioRepository
{
    private static readonly Dictionary<string, AppError> ErroresPorIndice = new()
    {
        ["UX_ClienteListaPrecio_Cliente_Lista"] = Errors.ListasPrecio.ListaYaAsignada
    };

    public Task<bool> ExisteClienteAsync(int clienteId, CancellationToken ct) =>
        dbContext.Cliente.AnyAsync(c => c.Id == clienteId && !c.IsDeleted, ct);

    public async Task<IReadOnlyList<ListaPrecio>> GetListasAsync(int clienteId, bool incluirInactivas, CancellationToken ct) =>
        await dbContext.ClienteListaPrecio
            .Where(c => c.ClienteId == clienteId && !c.IsDeleted)
            .Select(c => c.ListaPrecio)
            .Where(l => !l.IsDeleted && (l.Activo || incluirInactivas))
            .OrderBy(l => l.Codigo)
            .Select(ListaPrecioRepository.AEntidad)
            .ToListAsync(ct);

    public async Task<Result> AddAsync(int userId, int clienteId, int listaPrecioId, CancellationToken ct)
    {
        dbContext.ClienteListaPrecio.Add(new Models.ClienteListaPrecio
        {
            ClienteId = clienteId,
            ListaPrecioId = listaPrecioId,
            CreateUserId = userId,
            CreatedDateUtc = timeProvider.GetUtcNow().UtcDateTime
        });

        return await Guardado.GuardarAsync(dbContext, ErroresPorIndice, ct) is { } error ? Result.Failure(error) : Result.Success();
    }

    public async Task<Result> SoftDeleteAsync(int userId, int clienteId, int listaPrecioId, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;
        var filas = await dbContext.ClienteListaPrecio
            .Where(c => c.ClienteId == clienteId && c.ListaPrecioId == listaPrecioId && !c.IsDeleted)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.IsDeleted, true)
                .SetProperty(c => c.DeletedUserId, userId)
                .SetProperty(c => c.DeletedDateUtc, ahoraUtc), ct);

        return filas == 0 ? Result.Failure(Errors.ListasPrecio.ListaNoAsignada) : Result.Success();
    }
}
