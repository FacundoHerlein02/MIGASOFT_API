namespace BizCatalogos.Entities;

public class Sucursal
{
    public int Id { get; init; }

    public required string Codigo { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>
    /// Prefijo de la numeración interna, único y sin reutilizar: lo usan todos los tipos de documento de la sucursal,
    /// cada uno con su propio contador. Se carga una vez y no se cambia después de usarlo.
    /// </summary>
    public required string Prefijo { get; init; }

    /// <summary>Punto de venta con el que factura. Null = no puede emitir comprobantes fiscales.</summary>
    public int? PuntoVentaId { get; init; }

    /// <summary>Cliente al que se cargan sus ventas a quien no da sus datos. Null = solo vende eligiendo un cliente.</summary>
    public int? ClienteConsumidorFinalId { get; init; }

    /// <summary>Versión de la fila: cambia sola con cada modificación.</summary>
    public byte[] RowVersion { get; init; } = [];

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
