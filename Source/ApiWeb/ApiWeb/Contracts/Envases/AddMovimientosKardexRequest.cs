namespace ApiWeb.Contracts.Envases;

/// <summary>Lote de movimientos de envases. Se registra entero o no se registra nada.</summary>
public sealed record AddMovimientosKardexRequest
{
    public IReadOnlyList<MovimientoKardexRequest> Movimientos { get; init; } = [];
}
