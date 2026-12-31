namespace BizFacturacion.QueryResults;

/// <summary>Un comprobante en una búsqueda: solo los totales.</summary>
public sealed record ComprobanteResumen(
    int Id, string TipoCodigo, string? Letra, short? PuntoVenta, long Numero, DateOnly Fecha, int ClienteId, string Cliente,
    string? ReceptorNombre, string? CondicionVenta, decimal IVA, decimal OtrosTributos, decimal Total);
