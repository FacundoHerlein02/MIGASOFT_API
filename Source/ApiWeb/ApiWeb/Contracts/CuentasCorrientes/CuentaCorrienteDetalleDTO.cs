namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>Cuenta corriente con los datos del titular y de la moneda, para el ABM. Sin campos de auditoría.</summary>
public sealed record CuentaCorrienteDetalleDTO
{
    public required int Id { get; init; }
    public required int ClienteId { get; init; }
    public required string ClienteCodigo { get; init; }
    public required string ClienteRazonSocial { get; init; }
    public required string ClienteCUIT { get; init; }
    public required int MonedaId { get; init; }
    public required string MonedaCodigo { get; init; }
    public required string MonedaDescripcion { get; init; }
    public required decimal? LimiteCredito { get; init; }
    public required string? Observaciones { get; init; }
    public required bool Activo { get; init; }

    /// <summary>Lo que falta cancelar de toda la cuenta: lo que compraron el titular y sus autorizados, con los intereses.</summary>
    public required decimal Deuda { get; init; }

    /// <summary>Cuánto se puede comprar todavía. null = sin límite de crédito.</summary>
    public required decimal? Disponible { get; init; }

    /// <summary>Versión de la cuenta (base64 en el JSON). La UI la devuelve sin tocar en el PUT y en el DELETE.</summary>
    public required byte[] RowVersion { get; init; }
}
