namespace BizCuentasCorrientes.Commands;

/// <summary>Clientes que todavía no son titulares de una cuenta en la moneda pedida.</summary>
public sealed record BusquedaClientesSinCuentaCommand(int MonedaId, string Texto, int Limite);
