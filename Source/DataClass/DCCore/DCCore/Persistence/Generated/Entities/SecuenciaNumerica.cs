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

    public virtual ICollection<Comprobante> Comprobante { get; set; } = new List<Comprobante>();

    public virtual SecuenciaObjeto Objeto { get; set; } = null!;

    public virtual Sucursal? Sucursal { get; set; }

    public virtual TipoComprobante? TipoComprobante { get; set; }
}
