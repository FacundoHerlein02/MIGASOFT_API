using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ListaPrecioDetalle
{
    public int Id { get; set; }

    public int ListaPrecioId { get; set; }

    public int ArticuloId { get; set; }

    public decimal Precio { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual Articulo Articulo { get; set; } = null!;

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual ListaPrecio ListaPrecio { get; set; } = null!;

    public virtual Usuario? UpdatedUser { get; set; }
}
