namespace BizFacturacion.Entities;

public class PlanFinanciacion
{
    public int Id { get; set; }

    public string Descripcion { get; set; } = null!;

    public int? MarcaTarjetaId { get; set; }

    public short CantidadCuotas { get; set; }

    public decimal Coeficiente { get; set; }

    public short MesesPrimerVencimiento { get; set; }

    public short MesesEntreVencimientos { get; set; }

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }
}
