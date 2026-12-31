using BizCore.Results;
using BizFacturacion.Commands;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>Alta de una marca de tarjeta. La descripción no se repite.</summary>
public class AddMarcaTarjetaUseCase(IMarcaTarjetaRepository marcas)
{
    public async Task<Result<MarcaTarjeta>> ExecuteAsync(AltaMarcaTarjetaCommand comando, CancellationToken ct)
    {
        var descripcion = comando.Descripcion.Trim();
        if (await marcas.ExisteDescripcionAsync(descripcion, excluirId: null, ct))
            return Result<MarcaTarjeta>.Failure(Errors.Facturacion.MarcaTarjetaEnUso);

        // Si dos altas iguales llegan a la vez, el índice único frena la segunda y el repositorio devuelve 409.
        return await marcas.AddAsync(
            new MarcaTarjeta { Descripcion = descripcion, Activo = true, CreateUserId = comando.UserId }, ct);
    }
}
