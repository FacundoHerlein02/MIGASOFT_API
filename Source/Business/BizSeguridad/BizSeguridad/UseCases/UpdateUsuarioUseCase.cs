using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>
/// Modificación de un usuario con el estado final de sus datos y accesos, protegida por su RowVersion.
/// Desactivarlo invalida sus sesiones. Nadie se desactiva a sí mismo, SISTEMA no se toca y el cambio no puede dejar
/// al sistema sin administradores. Cada cambio de estado, de login o de accesos queda en la bitácora.
/// </summary>
public class UpdateUsuarioUseCase(
    IUnitOfWork unitOfWork,
    IUsuarioRepository usuarioRepository,
    IEventoSeguridadRepository eventoRepository,
    IBloqueoSeguridad bloqueo,
    ValidadorAccesos validador,
    GuardiaAdministradores guardia)
{
    public async Task<Result<UsuarioDetalle>> ExecuteAsync(ModificacionUsuarioCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<UsuarioDetalle>.Failure(Errors.Generales.UsuarioRequerido);

        if (comando.RowVersion.Length == 0)
            return Result<UsuarioDetalle>.Failure(Errors.Generales.VersionRequerida);

        // Se chequea aparte para distinguir 404 (no existe) de 409 (lo modificó otro usuario).
        var actual = await usuarioRepository.GetDetalleAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;
        var antes = actual.Value!;

        if (antes.EsSistema)
            return Result<UsuarioDetalle>.Failure(Errors.Seguridad.UsuarioSistema);

        var notificacion = new Notificacion();
        if (comando.Id == comando.UserId && !comando.Activo)
            notificacion.Agregar(Errors.Seguridad.AutoBaja);
        notificacion.Agregar(await validador.ValidarUsuarioAsync(comando.GrupoIds, comando.Excepciones, ct));
        if (notificacion.TieneErrores)
            return notificacion.ToFailure<UsuarioDetalle>();

        var modificacion = await unitOfWork.ExecuteInTransactionAsync<Result>(async token =>
        {
            await bloqueo.BloquearAsync(token);
            var habiaAdministrador = await guardia.HayAdministradorAsync(token);

            var escritura = await usuarioRepository.UpdateAsync(comando, token);
            if (!escritura.IsSuccess)
                return escritura;

            if (antes.Activo != comando.Activo)
            {
                // Inactivo no puede ingresar: lo que ya tiene emitido deja de servir en el momento.
                if (!comando.Activo)
                    await usuarioRepository.InvalidarSesionesAsync(comando.Id, null, token);
                await eventoRepository.RegistrarAsync(new EventoSeguridad(comando.Id,
                    comando.Activo ? TiposEventoSeguridad.Activacion : TiposEventoSeguridad.Desactivacion, comando.UserId), token);
            }

            // Comparación exacta: un cambio de mayúsculas también es un renombre.
            var nombreNuevo = comando.NombreUsuario.Trim();
            if (!string.Equals(antes.NombreUsuario, nombreNuevo, StringComparison.Ordinal))
                await eventoRepository.RegistrarAsync(new EventoSeguridad(comando.Id, TiposEventoSeguridad.NombreUsuarioModificado,
                    comando.UserId, $"{antes.NombreUsuario} -> {nombreNuevo}"), token);

            if (ReglasPermisos.CambiaronAccesos(antes, comando.GrupoIds, comando.Excepciones))
            {
                var despues = await usuarioRepository.GetDetalleAsync(comando.Id, token);
                await eventoRepository.RegistrarAsync(new EventoSeguridad(comando.Id, TiposEventoSeguridad.AccesosModificados,
                    comando.UserId, ReglasPermisos.DescribirAccesos(despues.Value!)), token);
            }

            return await guardia.VerificarAsync(habiaAdministrador, token);
        }, ct);

        // La UI necesita el RowVersion nuevo para seguir editando.
        return modificacion.IsSuccess
            ? await usuarioRepository.GetDetalleAsync(comando.Id, ct)
            : modificacion.ToFailure<UsuarioDetalle>();
    }
}
