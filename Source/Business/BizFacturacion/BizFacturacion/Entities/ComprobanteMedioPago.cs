namespace BizFacturacion.Entities;

/// <summary>Un pago de un comprobante. No se modifica ni se borra: se revierte con una nota de crédito.</summary>
public class ComprobanteMedioPago
{
    public int Id { get; init; }

    public int ComprobanteId { get; init; }

    public int TipoMedioPagoId { get; init; }

    /// <summary>Lo que se cobró, con el interés del plan incluido.</summary>
    public decimal Importe { get; init; }

    /// <summary>Solo tarjeta.</summary>
    public int? MarcaTarjetaId { get; init; }

    /// <summary>Solo tarjeta de crédito: de acá salen las cuotas. Null = un pago.</summary>
    public int? PlanFinanciacionId { get; init; }

    /// <summary>Solo cheque: el número y el banco viven en Cheque.</summary>
    public int? ChequeId { get; init; }

    /// <summary>Número de cupón o de transferencia.</summary>
    public string? NumeroReferencia { get; init; }

    public string? Observaciones { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }
}
