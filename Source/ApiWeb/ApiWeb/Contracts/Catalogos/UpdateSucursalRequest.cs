namespace ApiWeb.Contracts.Catalogos;

/// <summary>Estado final de una sucursal.</summary>
public sealed record UpdateSucursalRequest : IDatosSucursalRequest
{
    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    public string Codigo { get; init; } = string.Empty;

    public string Descripcion { get; init; } = string.Empty;

    /// <summary>Prefijo de su numeración interna. Solo cambia si la sucursal todavía no emitió ningún documento.</summary>
    public string Prefijo { get; init; } = string.Empty;

    /// <summary>Id del punto de venta con el que factura. Es el estado final: sin él, la sucursal deja de tener uno.</summary>
    public int? PuntoVentaId { get; init; }

    /// <summary>Id de su cliente consumidor final. Es el estado final: sin él, la sucursal deja de tener uno.</summary>
    public int? ClienteConsumidorFinalId { get; init; }
}
