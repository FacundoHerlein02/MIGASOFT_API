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

    public virtual ICollection<ComprobanteMedioPago> ComprobanteMedioPago { get; set; } = new List<ComprobanteMedioPago>();

    public virtual ICollection<PlanFinanciacion> PlanFinanciacion { get; set; } = new List<PlanFinanciacion>();
}
