using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class ListaPrecio
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public int MonedaId { get; set; }

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public bool EsPredeterminada { get; set; }

    public virtual ICollection<ClienteListaPrecio> ClienteListaPrecio { get; set; } = new List<ClienteListaPrecio>();

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual ICollection<ListaPrecioDetalle> ListaPrecioDetalle { get; set; } = new List<ListaPrecioDetalle>();

    public virtual Moneda Moneda { get; set; } = null!;

    public virtual Usuario? UpdatedUser { get; set; }
}
