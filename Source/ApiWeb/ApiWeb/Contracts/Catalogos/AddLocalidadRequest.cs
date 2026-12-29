namespace ApiWeb.Contracts.Catalogos;

/// <summary>Alta de una localidad. Nace activa.</summary>
public sealed record AddLocalidadRequest
{
    /// <summary>Provincia de la localidad. No cambia después del alta.</summary>
    public int ProvinciaId { get; init; }

    public string Nombre { get; init; } = string.Empty;
}
