namespace ApiWeb.Contracts.Clientes;

/// <summary>Cuenta corriente de un cliente. La moneda se muestra pero no se puede cambiar.</summary>
public sealed record CuentaCorrienteDTO
{
    public required int Id { get; init; }
    public required int MonedaId { get; init; }
    public required decimal? LimiteCredito { get; init; }
    public required string? Observaciones { get; init; }
    public required bool Activo { get; init; }
}
