using BizCatalogos.Commands;
using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>
/// Modificación de un punto de venta. El número es parte de sus comprobantes: desde que numeró el primero, no cambia.
/// </summary>
public class UpdatePuntoVentaUseCase(IUnitOfWork unitOfWork, IPuntoVentaRepository puntosVenta)
{
    public Task<Result<PuntoVenta>> ExecuteAsync(ModificacionPuntoVentaCommand comando, CancellationToken ct)
    {
        // Se bloquea antes de mirar si numeró: si no, un comprobante a medio emitir no se vería y quedaría con el número viejo.
        return unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var actual = await puntosVenta.GetByIdBloqueadoAsync(comando.Id, token);
            if (!actual.IsSuccess)
                return actual;

            var notificacion = new Notificacion();
            if (await puntosVenta.ExisteNumeroAsync(comando.Numero, comando.Id, token))
                notificacion.Agregar(Errors.Catalogos.PuntoVentaNumeroEnUso);
            if (comando.Numero != actual.Value!.Numero && await puntosVenta.TieneNumeracionAsync(actual.Value.Numero, token))
                notificacion.Agregar(Errors.Catalogos.PuntoVentaNumeroUsado);

            return notificacion.TieneErrores
                ? notificacion.ToFailure<PuntoVenta>()
                : await puntosVenta.UpdateAsync(new PuntoVenta
                {
                    Id = comando.Id,
                    Numero = comando.Numero,
                    Descripcion = comando.Descripcion.Trim(),
                    Activo = comando.Activo,
                    UpdatedUserId = comando.UserId,
                    RowVersion = comando.RowVersion
                }, token);
        }, ct);
    }
}
