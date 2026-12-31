namespace ApiWeb.Contracts.Facturacion;

/// <summary>Condición de venta: qué tipo de venta es y qué descuento lleva.</summary>
public sealed record CondicionVentaDTO
{
    public required int Id { get; init; }

    /// <summary>Código estable: CONTADO, TARJETA o CUENTA_CORRIENTE.</summary>
    public required string Codigo { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>Descuento sobre el precio de lista: 15 = 15 % menos.</summary>
    public required decimal DescuentoPorcentaje { get; init; }

    /// <summary>true = la venta se paga en cuotas propias y queda como deuda del cliente.</summary>
    public required bool RequiereCuentaCorriente { get; init; }

    public required bool Activo { get; init; }

    /// <summary>Se devuelve tal cual al modificarla.</summary>
    public required byte[] RowVersion { get; init; }
}
