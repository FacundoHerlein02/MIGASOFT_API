namespace BizCuentasCorrientes.Commands;

/// <summary>Alta de una cuenta corriente para un cliente ya existente (el titular).</summary>
public sealed record AltaCuentaCorrienteCommand(
    int UserId,
    int ClienteId,
    int MonedaId,
    decimal? LimiteCredito,
    string? Observaciones);
