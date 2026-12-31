namespace BizFacturacion.Entities;

/// <summary>
/// Comprobante de clientes: facturas, notas de crédito y débito, recibos. Extiende a Documento (mismo <see cref="Id"/>):
/// tipo, serie, número, fecha, origen, anulación y auditoría viven en la cabecera.
/// </summary>
public class Comprobante
{
    /// <summary>Mismo Id que su Documento.</summary>
    public int Id { get; init; }

    /// <summary>Quien compró: el titular de la cuenta o un autorizado. A su nombre sale el comprobante.</summary>
    public int ClienteId { get; init; }

    /// <summary>Cuenta que responde por la deuda. Null = contado o tarjeta.</summary>
    public int? ClienteCuentaCorrienteId { get; init; }

    public int MonedaId { get; init; }

    public decimal Cotizacion { get; init; }

    /// <summary>Null = el comprobante no tiene condición de venta (un recibo).</summary>
    public int? CondicionVentaId { get; init; }

    public int? PlanFinanciacionId { get; init; }

    public short CantidadCuotas { get; init; }

    /// <summary>Código que manda quien emite: el mismo pedido dos veces emite un solo comprobante.</summary>
    public Guid? ClaveEmision { get; init; }

    /// <summary>Suma de los renglones sin IVA, antes de los descuentos.</summary>
    public decimal SubTotal { get; init; }

    public decimal Descuento { get; init; }

    public decimal NetoGravado { get; init; }

    public decimal NoGravado { get; init; }

    public decimal Exento { get; init; }

    public decimal IVA { get; init; }

    /// <summary>Todos los tributos menos el IVA. El desglose está en DocumentoTributo.</summary>
    public decimal OtrosTributos { get; init; }

    public decimal Total { get; init; }

    /// <summary>False = el comprobante no mueve stock (p. ej. una nota de crédito por dinero).</summary>
    public bool AfectaStock { get; init; }

    public string? TipoAutorizacion { get; init; }

    public short? ReceptorDocTipo { get; init; }

    public string? ReceptorDocNro { get; init; }

    public string? ReceptorNombre { get; init; }

    /// <summary>Categoría de IVA que tenía el cliente al emitir: no cambia aunque después cambie la del cliente.</summary>
    public int? ReceptorCategoriaIVAId { get; init; }

    public string? CAE { get; init; }

    public DateOnly? CAEVencimiento { get; init; }
}
