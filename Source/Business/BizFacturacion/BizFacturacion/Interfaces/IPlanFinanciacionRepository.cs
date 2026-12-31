using BizCore.Results;
using BizFacturacion.Entities;

namespace BizFacturacion.Interfaces;

/// <summary>Persistencia de los planes de financiación. Uno dado de baja no se lee ni se modifica.</summary>
public interface IPlanFinanciacionRepository
{
    /// <summary>
    /// Planes sin baja: primero los propios y después los de cada marca, por cantidad de cuotas. Sin
    /// <paramref name="incluirInactivos"/>, solo los que se pueden usar: activos y, si son de una tarjeta, de una activa.
    /// </summary>
    Task<IReadOnlyList<PlanFinanciacion>> GetAllAsync(bool incluirInactivos, CancellationToken ct);

    /// <summary>Un plan sin baja, activo o no. Si no existe → FAC_PLAN_NO_ENCONTRADO.</summary>
    Task<Result<PlanFinanciacion>> GetByIdAsync(int id, CancellationToken ct);

    /// <summary>true si la marca existe, está activa y no está dada de baja.</summary>
    Task<bool> ExisteMarcaActivaAsync(int marcaTarjetaId, CancellationToken ct);

    /// <summary>Hay otro sin baja con esa descripción. excluirId deja afuera al propio.</summary>
    Task<bool> ExisteDescripcionAsync(string descripcion, int? excluirId, CancellationToken ct);

    /// <summary>true si ya hay un plan propio sin baja, activo o no, con esa cantidad de cuotas.</summary>
    Task<bool> ExistePropioConCuotasAsync(short cantidadCuotas, CancellationToken ct);

    /// <summary>
    /// Inserta y devuelve el plan con su Id. Descripción repetida → FAC_PLAN_DESCRIPCION_EN_USO; otro propio con las mismas
    /// cuotas → FAC_PLAN_CUOTAS_EN_USO.
    /// </summary>
    Task<Result<PlanFinanciacion>> AddAsync(PlanFinanciacion plan, CancellationToken ct);

    /// <summary>
    /// Guarda solo descripción y estado. Descripción repetida → FAC_PLAN_DESCRIPCION_EN_USO; otra versión →
    /// GEN_REGISTRO_MODIFICADO.
    /// </summary>
    Task<Result<PlanFinanciacion>> UpdateAsync(int userId, int id, string descripcion, bool activo, byte[] rowVersion, CancellationToken ct);

    /// <summary>Baja lógica. Si cambió la versión → GEN_REGISTRO_MODIFICADO.</summary>
    Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct);
}
