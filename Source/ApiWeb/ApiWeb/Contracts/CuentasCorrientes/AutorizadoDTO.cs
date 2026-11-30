namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>Autorizado de una cuenta corriente con los datos del cliente, para el ABM. Sin campos de auditoría.</summary>
public sealed record AutorizadoDTO
{
    public required int Id { get; init; }
    public required int CuentaCorrienteId { get; init; }
    public required int ClienteId { get; init; }
    public required string ClienteCodigo { get; init; }
    public required string ClienteRazonSocial { get; init; }
    public required string ClienteCUIT { get; init; }
    public required string? Observaciones { get; init; }
    public required bool Activo { get; init; }

    /// <summary>Lo que compró el autorizado en esta cuenta y sigue sin cancelar, en la moneda de la cuenta. Con deuda no se lo puede desvincular.</summary>
    public required decimal Deuda { get; init; }

    /// <summary>Versión del autorizado (base64 en el JSON). La UI la devuelve sin tocar en el PUT y en el DELETE.</summary>
    public required byte[] RowVersion { get; init; }
}
