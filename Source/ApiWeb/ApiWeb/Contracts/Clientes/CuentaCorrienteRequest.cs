namespace ApiWeb.Contracts.Clientes;

/// <summary>Datos de la cuenta corriente a crear junto con el cliente. El titular es el cliente nuevo.</summary>
public sealed record CuentaCorrienteRequest
{
    public int MonedaId { get; init; }

    /// <summary>Opcional.</summary>
    public decimal? LimiteCredito { get; init; }

    public string? Observaciones { get; init; }
}
