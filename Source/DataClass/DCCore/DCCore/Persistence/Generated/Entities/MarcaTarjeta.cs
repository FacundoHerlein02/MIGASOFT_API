using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class MarcaTarjeta
{
    public int Id { get; set; }

    public string Descripcion { get; set; } = null!;

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<ComprobanteMedioPago> ComprobanteMedioPago { get; set; } = new List<ComprobanteMedioPago>();

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual ICollection<PlanFinanciacion> PlanFinanciacion { get; set; } = new List<PlanFinanciacion>();

    public virtual Usuario? UpdatedUser { get; set; }
}
