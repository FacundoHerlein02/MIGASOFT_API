namespace BizCatalogos.Commands;

/// <summary>Alta de un punto de venta. Numero es el que se dio de alta en ARCA.</summary>
public sealed record AltaPuntoVentaCommand(int UserId, short Numero, string Descripcion);
