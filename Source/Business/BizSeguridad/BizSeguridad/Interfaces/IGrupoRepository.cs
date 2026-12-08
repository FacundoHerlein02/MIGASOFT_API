using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.QueryResults;

namespace BizSeguridad.Interfaces;

/// <summary>Persistencia de los grupos y sus permisos. Un grupo dado de baja no existe.</summary>
public interface IGrupoRepository
{
    /// <summary>Inserta el grupo con sus permisos y devuelve su Id. Código o nombre repetidos → SEG_GRUPO_*_EN_USO.</summary>
    Task<Result<int>> AddAsync(AltaGrupoCommand alta, CancellationToken ct);

    /// <summary>
    /// Deja el grupo en el estado del comando, comparando contra su RowVersion: los permisos que no vienen se quitan.
    /// Si ya no existe o cambió su versión → GEN_REGISTRO_MODIFICADO; nombre repetido → SEG_GRUPO_NOMBRE_EN_USO.
    /// </summary>
    Task<Result> UpdateAsync(ModificacionGrupoCommand modificacion, CancellationToken ct);

    /// <summary>Baja lógica. Si ya no existe o cambió su versión → GEN_REGISTRO_MODIFICADO.</summary>
    Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct);

    /// <summary>Detalle del grupo. 404 si no existe.</summary>
    Task<Result<GrupoDetalle>> GetDetalleAsync(int id, CancellationToken ct);

    /// <summary>Grupos vigentes (activos e inactivos), ordenados por nombre.</summary>
    Task<IReadOnlyList<GrupoResumen>> GetAllAsync(CancellationToken ct);

    /// <summary>El Id del grupo vigente (no dado de baja) con ese código; null si no existe.</summary>
    Task<int?> GetIdPorCodigoAsync(string codigo, CancellationToken ct);

    /// <summary>De los ids pedidos, los que no son un grupo vigente y activo.</summary>
    Task<IReadOnlyList<int>> BuscarInexistentesAsync(IReadOnlyList<int> ids, CancellationToken ct);
}
