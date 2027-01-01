namespace BizCuentasCorrientes.Commands;

/// <summary>Una compra a cargar en la cuenta. Deuda es todo lo que se va a deber, con el interés incluido.</summary>
public sealed record CompraCuentaCorriente(int CuentaId, int ClienteId, int MonedaId, decimal Deuda);
