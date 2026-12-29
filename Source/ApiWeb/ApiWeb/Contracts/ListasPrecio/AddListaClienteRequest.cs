namespace ApiWeb.Contracts.ListasPrecio;

/// <summary>Lista de precios que se le asigna a un cliente.</summary>
public sealed record AddListaClienteRequest
{
    public int ListaPrecioId { get; init; }
}
