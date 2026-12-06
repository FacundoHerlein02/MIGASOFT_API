using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Opcion
{
    public int Id { get; set; }

    public int? PadreId { get; set; }

    public string Codigo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public string? Tooltip { get; set; }

    public string? Icono { get; set; }

    public int Orden { get; set; }

    public int? PermisoId { get; set; }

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

    public virtual ICollection<Opcion> InversePadre { get; set; } = new List<Opcion>();

    public virtual Opcion? Padre { get; set; }

    public virtual Permiso? Permiso { get; set; }

    public virtual Usuario? UpdatedUser { get; set; }
}
