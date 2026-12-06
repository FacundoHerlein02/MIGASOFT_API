using BizCore.Results;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>Detalle de un usuario con sus grupos y sus excepciones.</summary>
public class GetUsuarioUseCase(IUsuarioRepository usuarioRepository)
{
    public Task<Result<UsuarioDetalle>> ExecuteAsync(int id, CancellationToken ct) => usuarioRepository.GetDetalleAsync(id, ct);
}
