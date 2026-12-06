using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class UsuarioGrupo
{
    public int Id { get; set; }

    public int UsuarioId { get; set; }

    public int GrupoId { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual Grupo Grupo { get; set; } = null!;

    public virtual Usuario Usuario { get; set; } = null!;
}
