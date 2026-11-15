using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Sucursal
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public virtual ICollection<Comprobante> Comprobante { get; set; } = new List<Comprobante>();

    public virtual ICollection<EnvaseKardex> EnvaseKardex { get; set; } = new List<EnvaseKardex>();

    public virtual ICollection<EnvaseStock> EnvaseStock { get; set; } = new List<EnvaseStock>();

    public virtual ICollection<SecuenciaNumerica> SecuenciaNumerica { get; set; } = new List<SecuenciaNumerica>();
}
