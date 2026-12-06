using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class TipoComprobante
{
    public int Id { get; set; }

    public int TipoComprobanteGrupoId { get; set; }

    public string Codigo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public string? Abreviatura { get; set; }

    public int? CodigoARCA { get; set; }

    public string? Letra { get; set; }

    public string? Signo { get; set; }

    public string? ImpactoStock { get; set; }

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

    public virtual ICollection<Documento> Documento { get; set; } = new List<Documento>();

    public virtual ICollection<SecuenciaNumerica> SecuenciaNumerica { get; set; } = new List<SecuenciaNumerica>();

    public virtual TipoComprobanteGrupo TipoComprobanteGrupo { get; set; } = null!;

    public virtual Usuario? UpdatedUser { get; set; }
}
