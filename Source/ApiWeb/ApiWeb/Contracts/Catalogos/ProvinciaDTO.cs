namespace ApiWeb.Contracts.Catalogos;

/// <summary>Provincia, para elegir la localidad.</summary>
public sealed record ProvinciaDTO
{
    public required int Id { get; init; }
    public required string Nombre { get; init; }
}
