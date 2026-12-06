using BizSeguridad.QueryResults;

namespace BizSeguridad.Interfaces;

/// <summary>Lectura del catálogo de permisos, que solo se carga por script.</summary>
public interface IPermisoRepository
{
    /// <summary>Permisos vigentes y activos, ordenados por módulo y código.</summary>
    Task<IReadOnlyList<PermisoItem>> GetAllAsync(CancellationToken ct);

    /// <summary>De los ids pedidos, los que no son un permiso vigente y activo.</summary>
    Task<IReadOnlyList<int>> BuscarInexistentesAsync(IReadOnlyList<int> ids, CancellationToken ct);
}
