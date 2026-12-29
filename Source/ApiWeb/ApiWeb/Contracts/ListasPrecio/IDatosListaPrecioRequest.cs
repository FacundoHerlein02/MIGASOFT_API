namespace ApiWeb.Contracts.ListasPrecio;

/// <summary>Datos que comparten el alta y la modificación de una lista: se validan igual.</summary>
public interface IDatosListaPrecioRequest
{
    string Codigo { get; }

    string Descripcion { get; }
}
