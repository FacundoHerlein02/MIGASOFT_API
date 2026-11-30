namespace ApiWeb.Contracts.Envases;

/// <summary>Modificación de un envase. El Id viene de la ruta, no del body.</summary>
public sealed record UpdateEnvaseRequest : IDatosEnvaseRequest
{
    /// <summary>Usuario que modifica. La API no tiene autenticación: lo informa la UI.</summary>
    public int UserId { get; init; }
    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];
    public string Codigo { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;
}
