namespace ApiWeb.Contracts.Catalogos;

/// <summary>Alta de un punto de venta. Nace activo.</summary>
public sealed record AddPuntoVentaRequest : IDatosPuntoVentaRequest
{
    /// <summary>El número dado de alta en ARCA, de 1 a 9999. Único para siempre: no se reutiliza ni después de una baja.</summary>
    public int Numero { get; init; }

    public string Descripcion { get; init; } = string.Empty;
}
