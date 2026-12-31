using System.Linq.Expressions;
using BizCore.Results;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;
using DCCore.Persistence;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCFacturacion.Repository;

public class CondicionVentaRepository(AppDbContext dbContext, TimeProvider timeProvider) : ICondicionVentaRepository
{
    // Solo se edita el descuento, que no está en ningún índice único.
    private static readonly Dictionary<string, AppError> SinIndices = [];

    private static readonly Expression<Func<Models.CondicionVenta, CondicionVenta>> AEntidad = c => new CondicionVenta
    {
        Id = c.Id,
        Codigo = c.Codigo,
        Descripcion = c.Descripcion,
        DescuentoPorcentaje = c.DescuentoPorcentaje,
        RequiereCuentaCorriente = c.RequiereCuentaCorriente,
        Activo = c.Activo,
        RowVersion = c.RowVersion
    };

    private static readonly Func<Models.CondicionVenta, CondicionVenta> Convertir = AEntidad.Compile();

    private IQueryable<Models.CondicionVenta> SinBaja => dbContext.CondicionVenta.Where(c => !c.IsDeleted);

    // Catálogo chico y sembrado: se trae completo (solo lo vigente), sin paginar.
    public async Task<IReadOnlyList<CondicionVenta>> GetAllAsync(CancellationToken ct) =>
        await SinBaja.Where(c => c.Activo).OrderBy(c => c.Descripcion).Select(AEntidad).ToListAsync(ct);

    public async Task<Result<CondicionVenta>> GetByIdAsync(int id, CancellationToken ct) =>
        await SinBaja.Where(c => c.Id == id).Select(AEntidad).FirstOrDefaultAsync(ct) is { } condicion
            ? Result<CondicionVenta>.Success(condicion)
            : Result<CondicionVenta>.Failure(Errors.Facturacion.CondicionVentaNoEncontrada);

    public async Task<Result<CondicionVenta>> UpdateDescuentoAsync(
        int userId, int id, decimal descuentoPorcentaje, byte[] rowVersion, CancellationToken ct)
    {
        var row = await SinBaja.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (row is null)
            return Result<CondicionVenta>.Failure(Errors.Facturacion.CondicionVentaNoEncontrada);

        // La fila se leyó recién: EF tiene que comparar contra la versión que vio quien edita.
        dbContext.Entry(row).Property(c => c.RowVersion).OriginalValue = rowVersion;

        row.DescuentoPorcentaje = descuentoPorcentaje;
        row.UpdatedUserId = userId;
        row.UpdatedDateUtc = timeProvider.GetUtcNow().UtcDateTime;

        return await Guardado.GuardarAsync(dbContext, SinIndices, ct) is { } error
            ? Result<CondicionVenta>.Failure(error)
            : Result<CondicionVenta>.Success(Convertir(row));
    }
}
