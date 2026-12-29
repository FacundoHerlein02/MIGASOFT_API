using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Entities;
using BizListaPrecio.Interfaces;

namespace BizListaPrecio.UseCases;

/// <summary>Asigna una lista activa a un cliente. Puede tener varias, de cualquier moneda. Devuelve la lista asignada.</summary>
public class AddListaClienteUseCase(IListaPrecioRepository listas, IClienteListaPrecioRepository listasCliente)
{
    private const string CampoLista = "la lista de precios activa";

    public async Task<Result<ListaPrecio>> ExecuteAsync(ListaClienteCommand comando, CancellationToken ct)
    {
        if (!await listasCliente.ExisteClienteAsync(comando.ClienteId, ct))
            return Result<ListaPrecio>.Failure(Errors.Clientes.NoEncontrado);

        var lista = await listas.GetByIdAsync(comando.ListaPrecioId, ct);
        if (!lista.IsSuccess || !lista.Value!.Activo)
            return Result<ListaPrecio>.Failure(Errors.ListasPrecio.ReferenciaInexistente(CampoLista, comando.ListaPrecioId));

        // La repetida la frena el índice único: no hace falta buscarla antes.
        var alta = await listasCliente.AddAsync(comando.UserId, comando.ClienteId, comando.ListaPrecioId, ct);
        return alta.IsSuccess ? lista : alta.ToFailure<ListaPrecio>();
    }
}
