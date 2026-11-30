namespace BizCuentasCorrientes.Commands;

/// <summary>Búsqueda por código, razón social o CUIT del cliente. MonedaId null = todas las monedas.</summary>
public sealed record BusquedaCuentasCorrientesCommand(string Texto, int Limite, int? MonedaId);
