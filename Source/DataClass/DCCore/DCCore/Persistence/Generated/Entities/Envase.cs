using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Envase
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

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<ClienteEnvaseSaldo> ClienteEnvaseSaldo { get; set; } = new List<ClienteEnvaseSaldo>();

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual ICollection<EnvaseKardex> EnvaseKardex { get; set; } = new List<EnvaseKardex>();

    public virtual ICollection<EnvaseStock> EnvaseStock { get; set; } = new List<EnvaseStock>();

    public virtual Usuario? UpdatedUser { get; set; }
}
