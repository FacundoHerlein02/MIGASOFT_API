namespace ApiWeb.Contracts.Envases;

/// <summary>Un movimiento de envases dentro del lote que manda la UI.</summary>
public sealed record MovimientoKardexRequest
{
    /// <summary>null o 0 = ajuste de stock: no toca el saldo de ningún cliente.</summary>
    public int? ClienteId { get; init; }
    public int EnvaseId { get; init; }
    public int SucursalId { get; init; }
    public string TipoMovimientoId { get; init; } = string.Empty;
    public DateTime FechaMovimiento { get; init; }
    public int Cantidad { get; init; }
    public string? Observaciones { get; init; }
}
