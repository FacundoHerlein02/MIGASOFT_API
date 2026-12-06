using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Cheque
{
    public int Id { get; set; }

    public string Tipo { get; set; } = null!;

    public int BancoId { get; set; }

    public string? SucursalBanco { get; set; }

    public string Numero { get; set; } = null!;

    public string? CUITEmisor { get; set; }

    public string? EmisorNombre { get; set; }

    public DateOnly FechaEmision { get; set; }

    public DateOnly FechaPago { get; set; }

    public decimal Importe { get; set; }

    public int MonedaId { get; set; }

    public bool EsDiferido { get; set; }

    public string? Observaciones { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public virtual Banco Banco { get; set; } = null!;

    public virtual ChequeKardex? ChequeKardex { get; set; }

    public virtual ComprobanteMedioPago? ComprobanteMedioPago { get; set; }

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Moneda Moneda { get; set; } = null!;

    public virtual Usuario? UpdatedUser { get; set; }
}
