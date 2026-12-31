namespace BizCatalogos.Commands;

/// <summary>Estado final de un punto de venta. El número solo puede cambiar si todavía no numeró ningún comprobante.</summary>
public sealed record ModificacionPuntoVentaCommand(
    int UserId, int Id, short Numero, string Descripcion, bool Activo, byte[] RowVersion);
