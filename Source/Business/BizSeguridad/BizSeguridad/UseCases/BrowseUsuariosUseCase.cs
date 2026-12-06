using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>Busca usuarios por login, nombre o apellido, con un texto mínimo y un tope de resultados.</summary>
public class BrowseUsuariosUseCase(IUsuarioRepository usuarioRepository)
{
    public async Task<Result<IReadOnlyList<UsuarioResumen>>> ExecuteAsync(BusquedaUsuariosCommand comando, CancellationToken ct)
    {
        if (!ReglasBusquedaUsuario.EsValida(comando.Texto, comando.Limite))
            return Result<IReadOnlyList<UsuarioResumen>>.Failure(Errors.Generales.ParametrosInvalidos);

        return Result<IReadOnlyList<UsuarioResumen>>.Success(
            await usuarioRepository.BrowseAsync(comando.Texto.Trim(), comando.Limite, ct));
    }
}
