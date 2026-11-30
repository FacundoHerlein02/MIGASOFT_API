namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>
/// Modificación de una cuenta corriente. No tiene ClienteId ni MonedaId: titular y moneda no se pueden cambiar.
/// </summary>
public sealed record UpdateCuentaCorrienteRequest : IDatosCuentaCorrienteRequest
{
    /// <summary>Usuario que modifica. La API no tiene autenticación: lo informa la UI.</summary>
    public int UserId { get; init; }

    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    /// <summary>null = sin límite.</summary>
    public decimal? LimiteCredito { get; init; }

    public string? Observaciones { get; init; }

    /// <summary>true por defecto: si la UI no lo manda, no desactiva la cuenta por accidente.</summary>
    public bool Activo { get; init; } = true;
}
