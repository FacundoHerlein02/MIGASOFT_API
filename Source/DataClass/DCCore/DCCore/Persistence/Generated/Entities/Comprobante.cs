using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Comprobante
{
    public int Id { get; set; }

    public int ClienteId { get; set; }

    public int? ClienteCuentaCorrienteId { get; set; }

    public int MonedaId { get; set; }

    public decimal Cotizacion { get; set; }

    public int? CondicionVentaId { get; set; }

    public int? PlanFinanciacionId { get; set; }

    public short CantidadCuotas { get; set; }

    public decimal SubTotal { get; set; }

    public decimal Descuento { get; set; }

    public decimal IVA { get; set; }

    public decimal Total { get; set; }

    public bool AfectaStock { get; set; }

    public string? TipoAutorizacion { get; set; }

    public short? ReceptorDocTipo { get; set; }

    public string? ReceptorDocNro { get; set; }

    public string? ReceptorNombre { get; set; }

    public string? CAE { get; set; }

    public DateOnly? CAEVencimiento { get; set; }

    public Guid? ClaveEmision { get; set; }

    public decimal NetoGravado { get; set; }

    public decimal NoGravado { get; set; }

    public decimal Exento { get; set; }

    public decimal OtrosTributos { get; set; }

    public int? ReceptorCategoriaIVAId { get; set; }

    public virtual ICollection<AutorizacionVenta> AutorizacionVenta { get; set; } = new List<AutorizacionVenta>();

    public virtual Cliente Cliente { get; set; } = null!;

    public virtual ClienteCuentaCorriente? ClienteCuentaCorriente { get; set; }

    public virtual ComprobanteCAE? ComprobanteCAE { get; set; }

    public virtual ICollection<ComprobanteDetalle> ComprobanteDetalle { get; set; } = new List<ComprobanteDetalle>();

    public virtual ICollection<ComprobanteMedioPago> ComprobanteMedioPago { get; set; } = new List<ComprobanteMedioPago>();

    public virtual ICollection<ComprobanteVencimiento> ComprobanteVencimiento { get; set; } = new List<ComprobanteVencimiento>();

    public virtual CondicionVenta? CondicionVenta { get; set; }

    public virtual Documento IdNavigation { get; set; } = null!;

    public virtual ICollection<Imputacion> Imputacion { get; set; } = new List<Imputacion>();

    public virtual Moneda Moneda { get; set; } = null!;

    public virtual PlanFinanciacion? PlanFinanciacion { get; set; }

    public virtual CategoriaIVA? ReceptorCategoriaIVA { get; set; }
}
