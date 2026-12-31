using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Localidad
{
    public int Id { get; set; }

    public int ProvinciaId { get; set; }

    public string Nombre { get; set; } = null!;

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<ClienteDireccion> ClienteDireccion { get; set; } = new List<ClienteDireccion>();

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual Provincia Provincia { get; set; } = null!;

    public virtual Usuario? UpdatedUser { get; set; }
}
