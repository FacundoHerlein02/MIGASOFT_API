using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ComprobanteMedioPago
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

    public virtual Cheque? Cheque { get; set; }

    public virtual ICollection<ChequeKardex> ChequeKardex { get; set; } = new List<ChequeKardex>();

    public virtual Comprobante Comprobante { get; set; } = null!;

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual MarcaTarjeta? MarcaTarjeta { get; set; }

    public virtual PlanFinanciacion? PlanFinanciacion { get; set; }

    public virtual TipoMedioPago TipoMedioPago { get; set; } = null!;
}
