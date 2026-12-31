using BizCatalogos.Commands;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>
/// Baja lógica de una sucursal. No se permite con stock: una sucursal dada de baja no puede mover mercadería ni envases,
/// así que lo que tuviera quedaría trabado. Sus documentos y su prefijo quedan como están.
/// </summary>
public class DeleteSucursalUseCase(ISucursalRepository sucursalRepository)
{
    public async Task<Result> ExecuteAsync(BajaSucursalCommand comando, CancellationToken ct)
    {
        // Llega por la query string, sin FluentValidation: se valida acá.
        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        // Se chequea antes del stock para distinguir 404 (no existe) de 422 (existe y no se puede).
        var actual = await sucursalRepository.GetByIdAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        return await sucursalRepository.TieneStockAsync(comando.Id, ct)
            ? Result.Failure(Errors.Catalogos.SucursalConStock)
            : await sucursalRepository.SoftDeleteAsync(comando.UserId, comando.Id, comando.RowVersion, ct);
    }
}
