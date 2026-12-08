using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>
/// Crea el primer administrador desde la consola del servidor (crear-admin): solo si no hay ningún usuario activo con
/// USUARIOS_ADMINISTRAR. Queda en ADMINISTRADORES con una clave temporal que tiene que cambiar al entrar. El autor es
/// SISTEMA; quién corrió el comando queda en el Detalle de la bitácora.
/// </summary>
public class AddAdministradorInicialUseCase(
    IUnitOfWork unitOfWork,
    IUsuarioRepository usuarioRepository,
    IGrupoRepository grupoRepository,
    IEventoSeguridadRepository eventoRepository,
    IHasherClaves hasher,
    IBloqueoSeguridad bloqueo,
    GuardiaAdministradores guardia)
{
    public async Task<Result<ClaveTemporal>> ExecuteAsync(AltaAdministradorInicialCommand comando, CancellationToken ct)
    {
        var grupoId = await grupoRepository.GetIdPorCodigoAsync(CodigosGrupo.Administradores, ct);
        if (grupoId is null)
            return Result<ClaveTemporal>.Failure(Errors.Seguridad.GrupoAdministradoresNoDisponible);

        // El hash se calcula antes de abrir la transacción: es lento a propósito.
        var clave = GeneradorClaveTemporal.Generar();
        var hash = hasher.Hashear(clave);

        var alta = await unitOfWork.ExecuteInTransactionAsync<Result<int>>(async token =>
        {
            // Con el bloqueo tomado, dos consolas a la vez no crean dos administradores.
            await bloqueo.BloquearAsync(token);
            if (await guardia.HayAdministradorAsync(token))
                return Result<int>.Failure(Errors.Seguridad.AdministradorExistente);

            var insercion = await usuarioRepository.AddAsync(new AltaUsuarioCommand(
                UsuarioSistema.Id, comando.NombreUsuario, comando.Nombre, comando.Apellido, null, [grupoId.Value], []), token);
            if (!insercion.IsSuccess)
                return insercion;

            // Recién insertado en esta misma transacción: existe seguro.
            await usuarioRepository.GuardarClaveAsync(
                new GuardadoClaveCommand(insercion.Value, hash, true, UsuarioSistema.Id), token);

            // Si ADMINISTRADORES está inactivo o le sacaron USUARIOS_ADMINISTRAR, el alta no deja un administrador: se deshace.
            if (!await guardia.HayAdministradorAsync(token))
                return Result<int>.Failure(Errors.Seguridad.GrupoAdministradoresNoDisponible);

            await eventoRepository.RegistrarAsync(
                new EventoSeguridad(insercion.Value, TiposEventoSeguridad.Alta, UsuarioSistema.Id, comando.Origen), token);
            return insercion;
        }, ct);

        return alta.IsSuccess
            ? Result<ClaveTemporal>.Success(new ClaveTemporal(alta.Value, clave))
            : alta.ToFailure<ClaveTemporal>();
    }
}
