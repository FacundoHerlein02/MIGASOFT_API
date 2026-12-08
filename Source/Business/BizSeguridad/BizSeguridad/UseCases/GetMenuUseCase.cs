using BizCore.Results;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>El menú que ve un usuario con estos permisos efectivos (los de su sesión).</summary>
public class GetMenuUseCase(IOpcionRepository opcionRepository)
{
    public async Task<Result<IReadOnlyList<OpcionMenu>>> ExecuteAsync(IReadOnlyCollection<string> permisos, CancellationToken ct) =>
        Result<IReadOnlyList<OpcionMenu>>.Success(ReglasMenu.Visibles(await opcionRepository.GetActivasAsync(ct), permisos));
}
