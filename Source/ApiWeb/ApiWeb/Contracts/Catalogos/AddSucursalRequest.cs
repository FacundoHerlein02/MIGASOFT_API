namespace ApiWeb.Contracts.Catalogos;

/// <summary>Alta de una sucursal.</summary>
public sealed record AddSucursalRequest : IDatosSucursalRequest
{
    public string Codigo { get; init; } = string.Empty;

    public string Descripcion { get; init; } = string.Empty;

    /// <summary>Prefijo de su numeración interna (p. ej. 0001). Único para siempre: no se reutiliza ni después de una baja.</summary>
    public string Prefijo { get; init; } = string.Empty;

    /// <summary>Id del punto de venta con el que factura, activo. Opcional: sin él no emite comprobantes fiscales.</summary>
    public int? PuntoVentaId { get; init; }

    /// <summary>
    /// Id del cliente al que se cargan sus ventas a quien no da sus datos: marcado como consumidor final y activo. Varias
    /// sucursales pueden compartirlo. Opcional: sin él, toda venta lleva un cliente.
    /// </summary>
    public int? ClienteConsumidorFinalId { get; init; }
}
