namespace BizTesoreria.Entities;

public class ChequeKardex
{
    public int Id { get; set; }

    public int ChequeId { get; set; }

    public string ChequeKardexTipoMovId { get; set; } = null!;

    public DateOnly FechaMovimiento { get; set; }

    public int? ComprobanteMedioPagoId { get; set; }

    public int? BancoId { get; set; }

    public int? ClienteId { get; set; }

    public string? Observaciones { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }
}
