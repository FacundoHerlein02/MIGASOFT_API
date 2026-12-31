using BizCatalogos.Commands;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>
/// Baja lógica de un punto de venta. No se permite si lo usa una sucursal vigente: se quedaría sin poder facturar. Sus
/// comprobantes quedan como están y su número no se vuelve a usar.
/// </summary>
public class DeletePuntoVentaUseCase(IPuntoVentaRepository puntosVenta)
{
    public async Task<Result> ExecuteAsync(BajaPuntoVentaCommand comando, CancellationToken ct)
    {
        // Llega por la query string, sin FluentValidation: se valida acá.
        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        // Se chequea antes del uso para distinguir 404 (no existe) de 422 (existe y no se puede).
        var actual = await puntosVenta.GetByIdAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        return await puntosVenta.LoUsanSucursalesAsync(comando.Id, ct)
            ? Result.Failure(Errors.Catalogos.PuntoVentaEnUso)
            : await puntosVenta.SoftDeleteAsync(comando.UserId, comando.Id, comando.RowVersion, ct);
    }
}
