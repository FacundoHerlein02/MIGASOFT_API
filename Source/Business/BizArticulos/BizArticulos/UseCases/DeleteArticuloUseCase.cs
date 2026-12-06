using BizArticulos.Commands;
using BizArticulos.Interfaces;
using BizCore.Interfaces;
using BizCore.Results;

namespace BizArticulos.UseCases;

/// <summary>
/// Baja lógica del artículo y sus códigos. No se permite con stock en alguna sucursal: esa mercadería existe y
/// quedaría sin forma de moverse.
/// </summary>
public class DeleteArticuloUseCase(
    IUnitOfWork unitOfWork,
    IArticuloRepository articuloRepository,
    IReferenciasArticulo referencias)
{
    public async Task<Result> ExecuteAsync(BajaArticuloCommand comando, CancellationToken ct)
    {
        // Llegan por la query string, sin FluentValidation: se validan acá.
        if (comando.UserId <= 0)
            return Result.Failure(Errors.Generales.UsuarioRequerido);

        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        // Se chequea aparte para distinguir 404 (no existe) de 409 (lo modificó otro usuario).
        if (!await articuloRepository.ExisteAsync(comando.ArticuloId, ct))
            return Result.Failure(Errors.Articulos.NoEncontrado);

        if (await referencias.TieneStockAsync(comando.ArticuloId, ct))
            return Result.Failure(Errors.Articulos.ConStock);

        // Artículo y códigos se dan de baja juntos o ninguno.
        return await unitOfWork.ExecuteInTransactionAsync(token => articuloRepository.SoftDeleteAsync(
            comando.UserId, comando.ArticuloId, comando.RowVersion, token), ct);
    }
}
