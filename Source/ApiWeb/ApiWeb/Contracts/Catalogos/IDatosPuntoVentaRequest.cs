namespace ApiWeb.Contracts.Catalogos;

/// <summary>Lo común al alta y a la modificación de un punto de venta, para validarlo una sola vez.</summary>
public interface IDatosPuntoVentaRequest
{
    int Numero { get; }
    string Descripcion { get; }
}
