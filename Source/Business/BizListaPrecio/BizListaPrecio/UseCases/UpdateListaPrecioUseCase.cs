using BizCore.Interfaces;
using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Entities;
using BizListaPrecio.Interfaces;

namespace BizListaPrecio.UseCases;

/// <summary>
/// Modificación de la cabecera de una lista. La moneda no cambia: los precios ya cargados pasarían a valer otra cosa.
/// Marcarla como predeterminada le saca la marca a la que lo era en su moneda.
/// </summary>
public class UpdateListaPrecioUseCase(IUnitOfWork unitOfWork, IListaPrecioRepository listas)
{
    public async Task<Result<ListaPrecio>> ExecuteAsync(ModificacionListaPrecioCommand comando, CancellationToken ct)
    {
        if (comando.RowVersion.Length == 0)
            return Result<ListaPrecio>.Failure(Errors.Generales.VersionRequerida);

        var actual = await listas.GetByIdAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        var lista = new ListaPrecio
        {
            Id = comando.Id,
            Codigo = comando.Codigo.Trim(),
            Descripcion = comando.Descripcion.Trim(),
            MonedaId = actual.Value!.MonedaId,
            Activo = comando.Activo,
            EsPredeterminada = comando.EsPredeterminada,
            UpdatedUserId = comando.UserId,
            RowVersion = comando.RowVersion
        };

        var notificacion = new Notificacion();
        if (lista is { EsPredeterminada: true, Activo: false })
            notificacion.Agregar(Errors.ListasPrecio.PredeterminadaInactiva);

        if (await listas.ExisteCodigoAsync(lista.Codigo, lista.Id, ct))
            notificacion.Agregar(Errors.ListasPrecio.CodigoEnUso);

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<ListaPrecio>();

        // Si la versión no coincide se deshace todo: la predeterminada anterior conserva la marca.
        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            if (lista.EsPredeterminada)
                await listas.QuitarPredeterminadaAsync(comando.UserId, lista.MonedaId, lista.Id, token);

            return await listas.UpdateAsync(lista, token);
        }, ct);
    }
}
