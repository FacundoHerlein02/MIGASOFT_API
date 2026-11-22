namespace BizClientes.Commands;

public sealed record CuentaCorrienteAlta(int MonedaId, decimal? LimiteCredito, string? Observaciones);
