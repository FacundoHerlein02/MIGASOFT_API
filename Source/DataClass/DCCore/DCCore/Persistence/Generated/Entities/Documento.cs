using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Documento
{
    public int Id { get; set; }

    public int TipoComprobanteId { get; set; }

    public int SecuenciaNumericaId { get; set; }

    public int SucursalId { get; set; }

    public short? PuntoVenta { get; set; }

    public string? Prefijo { get; set; }

    public long Numero { get; set; }

    public DateOnly Fecha { get; set; }

    public int? DocumentoOrigenId { get; set; }

    public string? Observaciones { get; set; }

    public bool Anulado { get; set; }

    public string? MotivoAnulacion { get; set; }

    public int? AnuladoUserId { get; set; }

    public DateTime? AnuladoDateUtc { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public short Anio { get; set; }

    public virtual Usuario? AnuladoUser { get; set; }

    public virtual ICollection<ArticuloKardex> ArticuloKardex { get; set; } = new List<ArticuloKardex>();

    public virtual Comprobante? Comprobante { get; set; }

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Documento? DocumentoOrigen { get; set; }

    public virtual ICollection<DocumentoTributo> DocumentoTributo { get; set; } = new List<DocumentoTributo>();

    public virtual ICollection<Documento> InverseDocumentoOrigen { get; set; } = new List<Documento>();

    public virtual SecuenciaNumerica SecuenciaNumerica { get; set; } = null!;

    public virtual Sucursal Sucursal { get; set; } = null!;

    public virtual TipoComprobante TipoComprobante { get; set; } = null!;
}
