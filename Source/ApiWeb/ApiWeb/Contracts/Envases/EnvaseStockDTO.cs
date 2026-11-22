namespace ApiWeb.Contracts.Envases;

public sealed record EnvaseStockDTO
{
    public required int Id { get; init; }
    public required int SucursalId { get; init; }
    public required string Sucursal { get; init; }
    public required int EnvaseId { get; init; }
    public required string Codigo { get; init; }
    public required string Envase { get; init; }
    public required int Stock { get; init; }
}
