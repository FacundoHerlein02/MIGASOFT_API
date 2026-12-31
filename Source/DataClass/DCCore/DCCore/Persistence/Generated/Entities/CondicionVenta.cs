using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class CondicionVenta
{
    public int Id { get; set; }

    public string Descripcion { get; set; } = null!;

    public bool RequiereCuentaCorriente { get; set; }

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public string Codigo { get; set; } = null!;

    public decimal DescuentoPorcentaje { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<Comprobante> Comprobante { get; set; } = new List<Comprobante>();

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual Usuario? UpdatedUser { get; set; }
}
