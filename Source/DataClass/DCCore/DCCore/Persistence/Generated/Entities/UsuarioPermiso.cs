using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class UsuarioPermiso
{
    public int Id { get; set; }

    public int UsuarioId { get; set; }

    public int PermisoId { get; set; }

    public bool Permitido { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual Permiso Permiso { get; set; } = null!;

    public virtual Usuario? UpdatedUser { get; set; }

    public virtual Usuario Usuario { get; set; } = null!;
}
