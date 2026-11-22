namespace BizFacturacion.Entities;

public class ComprobanteMedioPago
{
    public int Id { get; set; }

    public int ComprobanteId { get; set; }

    public int TipoMedioPagoId { get; set; }

    public decimal Importe { get; set; }

    public int? MarcaTarjetaId { get; set; }

    public int? PlanFinanciacionId { get; set; }

    public int? ChequeId { get; set; }

    public string? NumeroReferencia { get; set; }

    public string? Observaciones { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }
}
