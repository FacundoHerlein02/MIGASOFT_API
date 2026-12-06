using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>
/// Alta de un usuario con sus grupos y sus excepciones. Nace sin clave (no puede ingresar hasta que le asignen una
/// temporal) y queda registrado en la bitácora de seguridad.
/// </summary>
public class AddUsuarioUseCase(
    IUnitOfWork unitOfWork,
    IUsuarioRepository usuarioRepository,
    IEventoSeguridadRepository eventoRepository,
    IBloqueoSeguridad bloqueo,
    ValidadorAccesos validador)
{
    public async Task<Result<UsuarioDetalle>> ExecuteAsync(AltaUsuarioCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<UsuarioDetalle>.Failure(Errors.Generales.UsuarioRequerido);

        var validacion = await validador.ValidarUsuarioAsync(comando.GrupoIds, comando.Excepciones, ct);
        if (!validacion.IsSuccess)
            return validacion.ToFailure<UsuarioDetalle>();

        var alta = await unitOfWork.ExecuteInTransactionAsync<Result<int>>(async token =>
        {
            // Toda escritura de seguridad se serializa: un grupo no se puede dar de baja mientras se le suma un usuario.
            await bloqueo.BloquearAsync(token);

            var insercion = await usuarioRepository.AddAsync(comando, token);
            if (!insercion.IsSuccess)
                return insercion;

            await eventoRepository.RegistrarAsync(
                new EventoSeguridad(insercion.Value, TiposEventoSeguridad.Alta, comando.UserId), token);
            return insercion;
        }, ct);

        return alta.IsSuccess
            ? await usuarioRepository.GetDetalleAsync(alta.Value, ct)
            : alta.ToFailure<UsuarioDetalle>();
    }
}
