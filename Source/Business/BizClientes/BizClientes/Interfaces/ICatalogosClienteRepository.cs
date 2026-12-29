using BizClientes.Entities;

namespace BizClientes.Interfaces;

/// <summary>Catálogos de la ficha del cliente. Traen lo activo y sin baja, ordenado por descripción.</summary>
public interface ICatalogosClienteRepository
{
    Task<IReadOnlyList<TipoDireccion>> GetTiposDireccionAsync(CancellationToken ct);

    Task<IReadOnlyList<TipoContacto>> GetTiposContactoAsync(CancellationToken ct);
}
