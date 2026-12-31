namespace ApiWeb.Contracts.Facturacion;

/// <summary>Medio de pago con el que se puede cobrar.</summary>
public sealed record MedioPagoDTO
{
    public required int Id { get; init; }

    /// <summary>Código estable, por ejemplo EFECTIVO o TARJETA_CREDITO.</summary>
    public required string Codigo { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>true = el pago lleva marca de tarjeta y plan.</summary>
    public required bool EsTarjeta { get; init; }

    /// <summary>true = el pago lleva un número de referencia (cupón, transferencia, cheque).</summary>
    public required bool RequiereReferencia { get; init; }
}
