using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Interfaces;

namespace BizListaPrecio.UseCases;

/// <summary>Quita un precio de la lista. El artículo pasa a venderse al precio de la predeterminada, si lo tiene.</summary>
public class DeletePrecioUseCase(IPrecioRepository precios)
{
    public async Task<Result> ExecuteAsync(BajaPrecioCommand comando, CancellationToken ct)
    {
        // Llega por la query string, sin FluentValidation: se valida acá.
        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        // Se chequea aparte para distinguir 404 (no existe) de 409 (lo modificó otro usuario).
        var actuales = await precios.GetPorIdsAsync(comando.ListaPrecioId, [comando.DetalleId], ct);
        return actuales.Count == 0
            ? Result.Failure(Errors.ListasPrecio.PrecioNoEncontrado)
            : await precios.SoftDeleteAsync(comando.UserId, comando.ListaPrecioId, comando.DetalleId, comando.RowVersion, ct);
    }
}
