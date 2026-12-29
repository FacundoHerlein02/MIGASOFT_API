namespace ApiWeb.Contracts.Catalogos;

/// <summary>Moneda. Codigo es el ISO 4217 (ARS, USD).</summary>
public sealed record MonedaDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }
}
