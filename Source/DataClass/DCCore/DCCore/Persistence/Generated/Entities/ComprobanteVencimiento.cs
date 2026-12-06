using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ComprobanteVencimiento
{
    public int Id { get; set; }

    public int ComprobanteId { get; set; }

    public short NumeroCuota { get; set; }

    public DateOnly FechaVencimiento { get; set; }

    public decimal Importe { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public virtual Comprobante Comprobante { get; set; } = null!;

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual ICollection<Imputacion> Imputacion { get; set; } = new List<Imputacion>();
}
