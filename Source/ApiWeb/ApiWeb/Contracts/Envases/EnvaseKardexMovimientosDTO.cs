namespace ApiWeb.Contracts.Envases;

public sealed record EnvaseKardexMovimientosDTO
{
    public required int Id { get; init; }
    public int? ClienteId { get; init; }
    public string? RazonSocial { get; init; }
    public string? CUIT { get; init; }
    public required int EnvaseId { get; init; }
    public required string Envase { get; init; }
    public required string CodEnvase { get; init; }
    public required int SucursalId { get; init; }
    public required string Sucursal { get; init; }
    public required string TipoMovimientoId { get; init; }
    public required string Movimiento { get; init; }
    public required DateTime FechaMovimiento { get; init; }
    public required int Cantidad { get; init; }
    public string? Observaciones { get; init; }
}
