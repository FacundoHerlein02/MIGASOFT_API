using BizCore.Results;
using BizFacturacion.Commands;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>Baja lógica de un plan. Las ventas que lo usaron lo conservan, y su cantidad de cuotas queda libre para otro.</summary>
public class DeletePlanFinanciacionUseCase(IPlanFinanciacionRepository planes)
{
    public async Task<Result> ExecuteAsync(BajaPlanFinanciacionCommand comando, CancellationToken ct)
    {
        // Llega por la query string, sin FluentValidation: se valida acá.
        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        // Se lee antes para distinguir 404 (no existe) de 409 (otro usuario lo modificó).
        var actual = await planes.GetByIdAsync(comando.Id, ct);
        return actual.IsSuccess
            ? await planes.SoftDeleteAsync(comando.UserId, comando.Id, comando.RowVersion, ct)
            : actual;
    }
}
