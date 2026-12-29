using BizCore.Interfaces;
using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Entities;
using BizListaPrecio.Interfaces;

namespace BizListaPrecio.UseCases;

/// <summary>Alta de una lista. Si nace predeterminada, le saca la marca a la que lo era en su moneda.</summary>
public class AddListaPrecioUseCase(IUnitOfWork unitOfWork, IListaPrecioRepository listas)
{
    private const string CampoMoneda = "la moneda";

    public async Task<Result<ListaPrecio>> ExecuteAsync(AltaListaPrecioCommand comando, CancellationToken ct)
    {
        var lista = new ListaPrecio
        {
            Codigo = comando.Codigo.Trim(),
            Descripcion = comando.Descripcion.Trim(),
            MonedaId = comando.MonedaId,
            Activo = true,
            EsPredeterminada = comando.EsPredeterminada,
            CreateUserId = comando.UserId
        };

        var notificacion = new Notificacion();
        if (!await listas.ExisteMonedaAsync(lista.MonedaId, ct))
            notificacion.Agregar(Errors.ListasPrecio.ReferenciaInexistente(CampoMoneda, lista.MonedaId));

        if (await listas.ExisteCodigoAsync(lista.Codigo, excluirId: null, ct))
            notificacion.Agregar(Errors.ListasPrecio.CodigoEnUso);

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<ListaPrecio>();

        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            if (lista.EsPredeterminada)
                await listas.QuitarPredeterminadaAsync(comando.UserId, lista.MonedaId, excluirId: null, token);

            return await listas.AddAsync(lista, token);
        }, ct);
    }
}
