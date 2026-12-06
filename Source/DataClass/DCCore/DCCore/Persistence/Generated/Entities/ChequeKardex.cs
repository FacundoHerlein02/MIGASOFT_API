using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ChequeKardex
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

    public virtual Banco? Banco { get; set; }

    public virtual Cheque Cheque { get; set; } = null!;

    public virtual ChequeKardexTipoMov ChequeKardexTipoMov { get; set; } = null!;

    public virtual Cliente? Cliente { get; set; }

    public virtual ComprobanteMedioPago? ComprobanteMedioPago { get; set; }

    public virtual Usuario CreateUser { get; set; } = null!;
}
