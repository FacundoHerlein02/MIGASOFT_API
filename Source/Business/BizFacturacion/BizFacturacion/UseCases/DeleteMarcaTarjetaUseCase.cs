using BizCore.Results;
using BizFacturacion.Commands;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>Baja lógica de una marca de tarjeta. No se permite con planes vigentes: quedarían sin su tarjeta.</summary>
public class DeleteMarcaTarjetaUseCase(IMarcaTarjetaRepository marcas)
{
    public async Task<Result> ExecuteAsync(BajaMarcaTarjetaCommand comando, CancellationToken ct)
    {
        // Llega por la query string, sin FluentValidation: se valida acá.
        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        // Se chequea antes del uso para distinguir 404 (no existe) de 422 (existe y no se puede).
        var actual = await marcas.GetByIdAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        return await marcas.TienePlanesAsync(comando.Id, ct)
            ? Result.Failure(Errors.Facturacion.MarcaTarjetaConPlanes)
            : await marcas.SoftDeleteAsync(comando.UserId, comando.Id, comando.RowVersion, ct);
    }
}
