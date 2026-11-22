namespace BizCuentasCorrientes.Entities;

public class ComprobanteVencimiento
{
    public int Id { get; set; }

    public int ComprobanteId { get; set; }

    public short NumeroCuota { get; set; }

    public DateOnly FechaVencimiento { get; set; }

    public decimal Importe { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }
}
