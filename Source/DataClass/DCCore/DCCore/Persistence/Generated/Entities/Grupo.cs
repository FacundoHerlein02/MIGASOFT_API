using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Grupo
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public string Nombre { get; set; } = null!;

    public string? Descripcion { get; set; }

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual ICollection<GrupoPermiso> GrupoPermiso { get; set; } = new List<GrupoPermiso>();

    public virtual Usuario? UpdatedUser { get; set; }

    public virtual ICollection<UsuarioGrupo> UsuarioGrupo { get; set; } = new List<UsuarioGrupo>();
}
