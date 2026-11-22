namespace BizFacturacion.Entities;

public class ComprobanteDetalle
{
    public int Id { get; set; }

    public int ComprobanteId { get; set; }

    public short Orden { get; set; }

    public int ArticuloId { get; set; }

    public string Descripcion { get; set; } = null!;

    public decimal Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    public decimal Descuento { get; set; }

    public int AlicuotaIVAId { get; set; }

    public decimal AlicuotaIVA { get; set; }

    public decimal Neto { get; set; }

    public decimal IVA { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }
}
