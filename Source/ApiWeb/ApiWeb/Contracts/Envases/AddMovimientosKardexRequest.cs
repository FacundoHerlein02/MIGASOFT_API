namespace ApiWeb.Contracts.Envases;

/// <summary>Lote de movimientos de envases. Se registra entero o no se registra nada.</summary>
public sealed record AddMovimientosKardexRequest
{
    /// <summary>Usuario que registra el lote. La API no tiene autenticación: lo informa la UI.</summary>
    public int UserId { get; init; }
    public IReadOnlyList<MovimientoKardexRequest> Movimientos { get; init; } = [];
}
