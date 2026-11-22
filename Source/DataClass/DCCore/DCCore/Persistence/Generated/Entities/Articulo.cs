using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Articulo
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public int ArticuloTipoId { get; set; }

    public int ArticuloMedidaId { get; set; }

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

    public virtual AlicuotaIVA AlicuotaIVA { get; set; } = null!;

    public virtual ICollection<ArticuloCodigo> ArticuloCodigo { get; set; } = new List<ArticuloCodigo>();

    public virtual UnidadMedida ArticuloMedida { get; set; } = null!;

    public virtual ArticuloTipo ArticuloTipo { get; set; } = null!;

    public virtual ICollection<ComprobanteDetalle> ComprobanteDetalle { get; set; } = new List<ComprobanteDetalle>();

    public virtual ICollection<ListaPrecioDetalle> ListaPrecioDetalle { get; set; } = new List<ListaPrecioDetalle>();
}
