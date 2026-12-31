using BizClientes.Entities;

namespace BizClientes.Commands;

/// <summary>
/// Estado final del agregado del cliente. Cliente lleva el Id y el RowVersion que vio la UI.
/// En direcciones y contactos, Id 0 = fila nueva. EsConsumidorFinal null = no se indicó: queda como estaba.
/// </summary>
public sealed record ModificacionClienteCommand(
    int UserId,
    Cliente Cliente,
    IReadOnlyList<ClienteDireccion> Direcciones,
    IReadOnlyList<ClienteContacto> Contactos,
    IReadOnlyList<CuentaCorrienteModificacion> CuentasCorrientes,
    bool? EsConsumidorFinal = null);
