namespace ApiWeb.Contracts.Envases;

/// <summary>Un movimiento de kardex con sus Ids. ClienteId null = ajuste. Sin campos de auditoría.</summary>
public sealed record MovimientoKardexDTO
{
    public required int Id { get; init; }
    public required int? ClienteId { get; init; }
    public required int EnvaseId { get; init; }
    public required int SucursalId { get; init; }
    public required string TipoMovimientoId { get; init; }
    public required DateTime FechaMovimiento { get; init; }
    public required int Cantidad { get; init; }
    public required string? Observaciones { get; init; }
}
