namespace ApiWeb.Contracts.Envases;

/// <summary>Tipo de movimiento de kardex. Impacto: S suma stock y baja la deuda; R resta stock y la sube.</summary>
public sealed record TipoMovimientoKardexDTO
{
    public required string Id { get; init; }
    public required string Descripcion { get; init; }
    public required string Impacto { get; init; }
}
