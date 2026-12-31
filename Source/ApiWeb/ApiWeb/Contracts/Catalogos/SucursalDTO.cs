namespace ApiWeb.Contracts.Catalogos;

/// <summary>Sucursal. Prefijo es el de la numeración interna de sus documentos.</summary>
public sealed record SucursalDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }
    public required string Prefijo { get; init; }

    /// <summary>Punto de venta con el que factura, o null si todavía no tiene.</summary>
    public required int? PuntoVentaId { get; init; }

    /// <summary>Cliente al que se cargan sus ventas a quien no da sus datos, o null si no tiene.</summary>
    public required int? ClienteConsumidorFinalId { get; init; }

    /// <summary>Se devuelve tal cual al modificarla o darla de baja.</summary>
    public required byte[] RowVersion { get; init; }
}
