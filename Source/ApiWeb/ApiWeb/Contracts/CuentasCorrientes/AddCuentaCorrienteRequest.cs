namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>Alta de una cuenta corriente. El titular se elige de los clientes sin cuenta en esa moneda.</summary>
public sealed record AddCuentaCorrienteRequest : IDatosCuentaCorrienteRequest
{
    /// <summary>El titular de la cuenta.</summary>
    public int ClienteId { get; init; }

    public int MonedaId { get; init; }

    /// <summary>null = sin límite.</summary>
    public decimal? LimiteCredito { get; init; }

    public string? Observaciones { get; init; }
}
