namespace BizFacturacion.Commands;

/// <summary>Página de comprobantes. Todo filtro null trae todos. Tipo es el código (FACTA, FACTB...).</summary>
public sealed record FiltroComprobantes(
    DateOnly? Desde, DateOnly? Hasta, int? ClienteId, string? Tipo, long? Numero, int NumeroPagina, int TamanioPagina);
