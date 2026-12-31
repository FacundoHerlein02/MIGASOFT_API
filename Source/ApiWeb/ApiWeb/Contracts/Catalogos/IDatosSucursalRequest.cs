namespace ApiWeb.Contracts.Catalogos;

/// <summary>Lo común al alta y a la modificación de una sucursal, para validarlo una sola vez.</summary>
public interface IDatosSucursalRequest
{
    string Codigo { get; }
    string Descripcion { get; }
    string Prefijo { get; }
    int? PuntoVentaId { get; }
    int? ClienteConsumidorFinalId { get; }
}
