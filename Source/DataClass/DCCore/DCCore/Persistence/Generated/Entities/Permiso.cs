using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Permiso
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public string Modulo { get; set; } = null!;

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

    public virtual ICollection<GrupoPermiso> GrupoPermiso { get; set; } = new List<GrupoPermiso>();

    public virtual ICollection<Opcion> Opcion { get; set; } = new List<Opcion>();

    public virtual Usuario? UpdatedUser { get; set; }

    public virtual ICollection<UsuarioPermiso> UsuarioPermiso { get; set; } = new List<UsuarioPermiso>();
}
