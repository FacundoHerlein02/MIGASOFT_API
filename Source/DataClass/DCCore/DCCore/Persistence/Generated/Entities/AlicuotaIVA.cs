using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class AlicuotaIVA
{
    public int Id { get; set; }

    public decimal Alicuota { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public virtual ICollection<Articulo> Articulo { get; set; } = new List<Articulo>();

    public virtual ICollection<ComprobanteDetalle> ComprobanteDetalle { get; set; } = new List<ComprobanteDetalle>();
}
