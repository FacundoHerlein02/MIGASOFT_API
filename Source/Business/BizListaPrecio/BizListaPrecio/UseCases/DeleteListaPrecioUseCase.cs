using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Interfaces;

namespace BizListaPrecio.UseCases;

/// <summary>
/// Baja lógica de una lista. No se permite si es la predeterminada (los clientes sin lista se quedarían sin precio) ni si
/// la tiene algún cliente vigente (pasaría a pagar otro precio sin que nadie lo decida).
/// </summary>
public class DeleteListaPrecioUseCase(IListaPrecioRepository listas)
{
    public async Task<Result> ExecuteAsync(BajaListaPrecioCommand comando, CancellationToken ct)
    {
        // Llega por la query string, sin FluentValidation: se valida acá.
        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        var actual = await listas.GetByIdAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        if (actual.Value!.EsPredeterminada)
            return Result.Failure(Errors.ListasPrecio.PredeterminadaConBaja);

        return await listas.TieneClientesAsync(comando.Id, ct)
            ? Result.Failure(Errors.ListasPrecio.ConClientes)
            : await listas.SoftDeleteAsync(comando.UserId, comando.Id, comando.RowVersion, ct);
    }
}
