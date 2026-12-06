using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class SecuenciaNumerica
{
    public int Id { get; set; }

    public short ObjetoId { get; set; }

    public int? TipoComprobanteId { get; set; }

    public int? SucursalId { get; set; }

    public short Anio { get; set; }

    public short? PuntoVenta { get; set; }

    public string? Prefijo { get; set; }

    public long UltimoNumero { get; set; }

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

    public virtual SecuenciaObjeto Objeto { get; set; } = null!;

    public virtual Sucursal? Sucursal { get; set; }

    public virtual TipoComprobante? TipoComprobante { get; set; }

    public virtual Usuario? UpdatedUser { get; set; }
}
