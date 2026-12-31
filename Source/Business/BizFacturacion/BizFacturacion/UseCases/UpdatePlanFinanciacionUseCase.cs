using BizCore.Results;
using BizFacturacion.Commands;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>
/// Modificación de un plan: solo descripción y estado. La tarjeta, las cuotas y el interés no cambian nunca, porque las
/// ventas hechas apuntan al plan. Para otro interés se carga otro plan.
/// </summary>
public class UpdatePlanFinanciacionUseCase(IPlanFinanciacionRepository planes)
{
    public async Task<Result<PlanFinanciacion>> ExecuteAsync(ModificacionPlanFinanciacionCommand comando, CancellationToken ct)
    {
        // Se chequea antes que la descripción para distinguir 404 (no existe) de 409 (repetida).
        var actual = await planes.GetByIdAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        var descripcion = comando.Descripcion.Trim();
        return await planes.ExisteDescripcionAsync(descripcion, comando.Id, ct)
            ? Result<PlanFinanciacion>.Failure(Errors.Facturacion.PlanDescripcionEnUso)
            : await planes.UpdateAsync(comando.UserId, comando.Id, descripcion, comando.Activo, comando.RowVersion, ct);
    }
}
