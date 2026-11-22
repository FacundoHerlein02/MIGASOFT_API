using BizClientes.Entities;

namespace BizClientes.Commands;

public sealed record AltaClienteCommand(
    int UserId,
    Cliente Cliente,
    IReadOnlyList<ClienteDireccion> Direcciones,
    IReadOnlyList<ClienteContacto> Contactos,
    CuentaCorrienteAlta? CuentaCorriente);
