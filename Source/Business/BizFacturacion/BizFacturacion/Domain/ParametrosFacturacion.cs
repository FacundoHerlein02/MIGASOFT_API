namespace BizFacturacion.Domain;

/// <summary>
/// Valores que cambian por resolución de ARCA y salen de la configuración. ImporteReceptorObligatorio: desde ese total,
/// inclusive, una venta a consumidor final lleva nombre y DNI.
/// </summary>
public sealed record ParametrosFacturacion(decimal ImporteReceptorObligatorio);
