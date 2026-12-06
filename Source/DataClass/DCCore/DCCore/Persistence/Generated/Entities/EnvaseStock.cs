using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class EnvaseStock
{
    public int Id { get; set; }

    public int SucursalId { get; set; }

    public int EnvaseId { get; set; }

    public int Stock { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Envase Envase { get; set; } = null!;

    public virtual Sucursal Sucursal { get; set; } = null!;

    public virtual Usuario? UpdatedUser { get; set; }
}
