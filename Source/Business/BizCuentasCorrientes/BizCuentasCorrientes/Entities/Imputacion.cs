namespace BizCuentasCorrientes.Entities;

public class Imputacion
{
    public int Id { get; set; }

    public int ComprobanteVencimientoId { get; set; }

    public int ComprobanteOrigenId { get; set; }

    public DateOnly FechaImputacion { get; set; }

    public decimal Importe { get; set; }

    public string? Observaciones { get; set; }

    public bool Anulado { get; set; }

    public string? MotivoAnulacion { get; set; }

    public int? AnuladoUserId { get; set; }

    public DateTime? AnuladoDateUtc { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }
}
