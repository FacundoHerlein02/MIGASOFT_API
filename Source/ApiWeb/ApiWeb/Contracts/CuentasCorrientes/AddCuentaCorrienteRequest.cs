namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>Alta de una cuenta corriente. El titular se elige de los clientes sin cuenta en esa moneda.</summary>
public sealed record AddCuentaCorrienteRequest : IDatosCuentaCorrienteRequest
{
    /// <summary>Usuario que da de alta. La API no tiene autenticación: lo informa la UI.</summary>
    public int UserId { get; init; }

    /// <summary>El titular de la cuenta.</summary>
    public int ClienteId { get; init; }

    public int MonedaId { get; init; }

    /// <summary>null = sin límite.</summary>
    public decimal? LimiteCredito { get; init; }

    public string? Observaciones { get; init; }
}
