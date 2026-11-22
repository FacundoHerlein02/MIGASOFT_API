using BizClientes.Entities;
using BizCuentasCorrientes.Entities;

namespace BizClientes.QueryResults;

/// <summary>
/// El agregado completo del cliente, sin filas borradas, tal como lo edita la pantalla de modificación.
/// El RowVersion del cliente protege a todo el agregado.
/// </summary>
public sealed record ClienteDetalle(
    Cliente Cliente,
    IReadOnlyList<ClienteDireccion> Direcciones,
    IReadOnlyList<ClienteContacto> Contactos,
    IReadOnlyList<ClienteCuentaCorriente> CuentasCorrientes);
