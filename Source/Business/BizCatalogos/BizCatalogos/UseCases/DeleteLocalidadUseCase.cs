using BizCatalogos.Commands;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>
/// Baja lógica de una localidad. No se permite si la usa un cliente vigente: su ficha no se podría volver a guardar sin
/// cambiarla. Para dejar de ofrecerla alcanza con desactivarla.
/// </summary>
public class DeleteLocalidadUseCase(ILocalidadRepository localidadRepository)
{
    public async Task<Result> ExecuteAsync(BajaLocalidadCommand comando, CancellationToken ct)
    {
        // Llega por la query string, sin FluentValidation: se valida acá.
        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        // Se chequea antes del uso para distinguir 404 (no existe) de 422 (existe y no se puede).
        var actual = await localidadRepository.GetByIdAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        return await localidadRepository.LaUsanClientesAsync(comando.Id, ct)
            ? Result.Failure(Errors.Catalogos.LocalidadEnUso)
            : await localidadRepository.SoftDeleteAsync(comando.UserId, comando.Id, comando.RowVersion, ct);
    }
}
