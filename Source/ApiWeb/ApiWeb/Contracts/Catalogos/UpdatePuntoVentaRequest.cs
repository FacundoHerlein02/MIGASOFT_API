namespace ApiWeb.Contracts.Catalogos;

/// <summary>Estado final de un punto de venta.</summary>
public sealed record UpdatePuntoVentaRequest : IDatosPuntoVentaRequest
{
    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    /// <summary>El número dado de alta en ARCA. Solo cambia si todavía no numeró ningún comprobante.</summary>
    public int Numero { get; init; }

    public string Descripcion { get; init; } = string.Empty;

    /// <summary>Obligatorio. false = las sucursales que lo usan no pueden facturar.</summary>
    public bool? Activo { get; init; }
}
