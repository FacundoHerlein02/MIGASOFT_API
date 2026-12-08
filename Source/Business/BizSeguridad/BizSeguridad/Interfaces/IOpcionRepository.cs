using BizSeguridad.QueryResults;

namespace BizSeguridad.Interfaces;

/// <summary>Lectura del menú (Opcion), que solo se carga por script.</summary>
public interface IOpcionRepository
{
    /// <summary>Las opciones vigentes y activas, sin filtrar por permisos (el filtro es de ReglasMenu).</summary>
    Task<IReadOnlyList<OpcionCatalogo>> GetActivasAsync(CancellationToken ct);
}
