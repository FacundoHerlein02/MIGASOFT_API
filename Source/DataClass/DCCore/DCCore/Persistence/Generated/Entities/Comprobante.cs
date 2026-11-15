using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Comprobante
{
    public int Id { get; set; }

    public int TipoComprobanteId { get; set; }

    public int SecuenciaNumericaId { get; set; }

    public int SucursalId { get; set; }

    public short? PuntoVenta { get; set; }

    public string? Prefijo { get; set; }

    public long Numero { get; set; }

    public DateOnly Fecha { get; set; }

    public int ClienteId { get; set; }

    public int? ClienteCuentaCorrienteId { get; set; }

    public int MonedaId { get; set; }

    public decimal Cotizacion { get; set; }

    public int CondicionVentaId { get; set; }

    public int? PlanFinanciacionId { get; set; }

    public short CantidadCuotas { get; set; }

    public decimal SubTotal { get; set; }

    public decimal Descuento { get; set; }

    public decimal IVA { get; set; }

    public decimal PercepcionIIBB { get; set; }

    public decimal Total { get; set; }

    public bool AfectaStock { get; set; }

    public int? ComprobanteOrigenId { get; set; }

    public string? TipoAutorizacion { get; set; }

    public short? ReceptorDocTipo { get; set; }

    public string? ReceptorDocNro { get; set; }

    public string? ReceptorNombre { get; set; }

    public string? CAE { get; set; }

    public DateOnly? CAEVencimiento { get; set; }

    public string? Observaciones { get; set; }

    public bool Anulado { get; set; }

    public string? MotivoAnulacion { get; set; }

    public int? AnuladoUserId { get; set; }

    public DateTime? AnuladoDateUtc { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public virtual Cliente Cliente { get; set; } = null!;

    public virtual ClienteCuentaCorriente? ClienteCuentaCorriente { get; set; }

    public virtual ComprobanteCAE? ComprobanteCAE { get; set; }

    public virtual ICollection<ComprobanteDetalle> ComprobanteDetalle { get; set; } = new List<ComprobanteDetalle>();

    public virtual ICollection<ComprobanteMedioPago> ComprobanteMedioPago { get; set; } = new List<ComprobanteMedioPago>();

    public virtual Comprobante? ComprobanteOrigen { get; set; }

    public virtual ICollection<ComprobanteVencimiento> ComprobanteVencimiento { get; set; } = new List<ComprobanteVencimiento>();

    public virtual CondicionVenta CondicionVenta { get; set; } = null!;

    public virtual ICollection<Imputacion> Imputacion { get; set; } = new List<Imputacion>();

    public virtual ICollection<Comprobante> InverseComprobanteOrigen { get; set; } = new List<Comprobante>();

    public virtual Moneda Moneda { get; set; } = null!;

    public virtual PlanFinanciacion? PlanFinanciacion { get; set; }

    public virtual SecuenciaNumerica SecuenciaNumerica { get; set; } = null!;

    public virtual Sucursal Sucursal { get; set; } = null!;

    public virtual TipoComprobante TipoComprobante { get; set; } = null!;
}
