namespace BizFacturacion.Entities;

/// <summary>
/// En cuántas cuotas se paga y con qué interés. Después del alta solo cambian la descripción y si está activo: el pago
/// con tarjeta guarda qué plan se usó, no sus cuotas. Otro interés es otro plan.
/// </summary>
public class PlanFinanciacion
{
    public int Id { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>null = plan propio (cuenta corriente). Con valor, un plan de esa tarjeta.</summary>
    public int? MarcaTarjetaId { get; init; }

    public short CantidadCuotas { get; init; }

    /// <summary>Por cuánto se multiplica el importe financiado: 1 = sin interés, 1.15 = 15 % más.</summary>
    public decimal Coeficiente { get; init; }

    /// <summary>Meses desde la compra hasta la primera cuota.</summary>
    public short MesesPrimerVencimiento { get; init; }

    /// <summary>Meses entre una cuota y la siguiente.</summary>
    public short MesesEntreVencimientos { get; init; }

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
