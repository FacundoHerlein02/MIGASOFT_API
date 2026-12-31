namespace BizFacturacion.Entities;

/// <summary>Con qué se paga: efectivo, cheque, transferencia o tarjeta. Catálogo de sistema: solo se carga por script.</summary>
public class TipoMedioPago
{
    public int Id { get; init; }

    /// <summary>Código estable: es el que lee el código. La descripción puede cambiar.</summary>
    public required string Codigo { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>El pago lleva marca de tarjeta y plan.</summary>
    public bool EsTarjeta { get; init; }

    /// <summary>El pago lleva un número de referencia (cupón, transferencia, cheque).</summary>
    public bool RequiereReferencia { get; init; }

    public bool Activo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
