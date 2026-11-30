namespace ApiWeb.Contracts.Clientes;

/// <summary>Cambios a una cuenta corriente existente. No tiene MonedaId: cambiar la moneda es imposible por diseño.</summary>
public sealed record CuentaCorrienteModificacionRequest
{
    public int Id { get; init; }

    /// <summary>El rowVersion de la cuenta que vino en el GET del cliente, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    public decimal? LimiteCredito { get; init; }

    public string? Observaciones { get; init; }

    public bool Activo { get; init; } = true;
}