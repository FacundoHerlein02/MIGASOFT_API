namespace ApiWeb.Contracts.Facturacion;

/// <summary>Alta de una marca de tarjeta. Nace activa.</summary>
public sealed record AddMarcaTarjetaRequest
{
    /// <summary>Única entre las vigentes, sin distinguir mayúsculas.</summary>
    public string Descripcion { get; init; } = string.Empty;
}
