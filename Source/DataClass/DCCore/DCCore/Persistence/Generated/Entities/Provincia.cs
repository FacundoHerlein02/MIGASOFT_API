using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Provincia
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public string Nombre { get; set; } = null!;

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual ICollection<DocumentoTributo> DocumentoTributo { get; set; } = new List<DocumentoTributo>();

    public virtual ICollection<Localidad> Localidad { get; set; } = new List<Localidad>();

    public virtual Usuario? UpdatedUser { get; set; }
}
