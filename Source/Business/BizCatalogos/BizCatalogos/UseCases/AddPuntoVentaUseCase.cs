using BizCatalogos.Commands;
using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Alta de un punto de venta. Sus contadores se crean solos con el primer comprobante de cada tipo.</summary>
public class AddPuntoVentaUseCase(IPuntoVentaRepository puntosVenta)
{
    public async Task<Result<PuntoVenta>> ExecuteAsync(AltaPuntoVentaCommand comando, CancellationToken ct)
    {
        if (await puntosVenta.ExisteNumeroAsync(comando.Numero, excluirId: null, ct))
            return Result<PuntoVenta>.Failure(Errors.Catalogos.PuntoVentaNumeroEnUso);

        // Si dos altas iguales llegan a la vez, el índice único frena la segunda y el repositorio devuelve 409.
        return await puntosVenta.AddAsync(new PuntoVenta
        {
            Numero = comando.Numero,
            Descripcion = comando.Descripcion.Trim(),
            Activo = true,
            CreateUserId = comando.UserId
        }, ct);
    }
}
