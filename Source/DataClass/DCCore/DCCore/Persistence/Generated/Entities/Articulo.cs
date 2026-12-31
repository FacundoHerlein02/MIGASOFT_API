using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Articulo
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public string ArticuloTipoId { get; set; } = null!;

    public int UnidadMedidaId { get; set; }

    public bool ControlaStock { get; set; }

    public int AlicuotaIVAId { get; set; }

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public string TratamientoIVA { get; set; } = null!;

    public virtual AlicuotaIVA AlicuotaIVA { get; set; } = null!;

    public virtual ICollection<ArticuloCodigo> ArticuloCodigo { get; set; } = new List<ArticuloCodigo>();

    public virtual ICollection<ArticuloKardex> ArticuloKardex { get; set; } = new List<ArticuloKardex>();

    public virtual ICollection<ArticuloStock> ArticuloStock { get; set; } = new List<ArticuloStock>();

    public virtual ArticuloTipo ArticuloTipo { get; set; } = null!;

    public virtual ICollection<ComprobanteDetalle> ComprobanteDetalle { get; set; } = new List<ComprobanteDetalle>();

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual ICollection<ListaPrecioDetalle> ListaPrecioDetalle { get; set; } = new List<ListaPrecioDetalle>();

    public virtual UnidadMedida UnidadMedida { get; set; } = null!;

    public virtual Usuario? UpdatedUser { get; set; }
}
