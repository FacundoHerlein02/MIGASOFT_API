namespace BizFacturacion.Entities;

/// <summary>
/// Qué tipo de venta es: define el descuento y si genera deuda. Catálogo de sistema: se carga por script y desde la API
/// solo cambia el descuento. Cuándo vence cada cuota lo dice el plan de financiación.
/// </summary>
public class CondicionVenta
{
    public int Id { get; init; }

    /// <summary>Código estable: es el que lee el código. La descripción puede cambiar.</summary>
    public required string Codigo { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>Descuento sobre el precio de lista: 15 = 15 % menos.</summary>
    public decimal DescuentoPorcentaje { get; init; }

    /// <summary>La venta genera cuotas y deuda en la cuenta corriente.</summary>
    public bool RequiereCuentaCorriente { get; init; }

    public bool Activo { get; init; }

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
