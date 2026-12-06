using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ArticuloStock
{
    public int Id { get; set; }

    public int SucursalId { get; set; }

    public int ArticuloId { get; set; }

    public decimal Stock { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public virtual Articulo Articulo { get; set; } = null!;

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Sucursal Sucursal { get; set; } = null!;

    public virtual Usuario? UpdatedUser { get; set; }
}
