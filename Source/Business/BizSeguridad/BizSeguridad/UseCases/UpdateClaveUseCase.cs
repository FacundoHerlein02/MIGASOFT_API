using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>
/// El usuario de la sesión cambia su propia clave (también la temporal de un reseteo). Pide la actual: un token robado
/// no alcanza para quedarse con la cuenta. Una actual incorrecta cuenta como intento fallido y puede bloquear, igual que
/// en el login. Al cambiarla se cierran las otras sesiones y esta sigue con un token nuevo.
/// </summary>
public class UpdateClaveUseCase(
    IUnitOfWork unitOfWork,
    ISesionRepository sesionRepository,
    IUsuarioRepository usuarioRepository,
    IEventoSeguridadRepository eventoRepository,
    IHasherClaves hasher,
    IEmisorTokens emisorTokens,
    IBloqueoSeguridad bloqueo,
    ParametrosIngreso parametros,
    TimeProvider timeProvider)
{
    private const string DetalleClaveActualIncorrecta = "Clave actual incorrecta al cambiar la clave.";

    public async Task<Result<ClaveCambiada>> ExecuteAsync(CambioClaveCommand cambio, CancellationToken ct)
    {
        var politica = PoliticaClave.Validar(cambio.ClaveNueva, cambio.NombreUsuario);
        if (!politica.IsSuccess)
            return politica.ToFailure<ClaveCambiada>();

        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;
        var usuario = await sesionRepository.GetDatosIngresoAsync(cambio.NombreUsuario, ct);
        if (usuario is null || usuario.Id != cambio.UsuarioId || usuario.ClaveHash is null)
            return Result<ClaveCambiada>.Failure(Errors.Seguridad.SesionInvalida);

        // Bloqueado no se verifica la clave: si no, con un token robado se seguirían probando claves durante el bloqueo.
        if (ReglasIngreso.EstaBloqueado(usuario.BloqueadoHastaUtc, ahoraUtc))
            return Result<ClaveCambiada>.Failure(
                Errors.Seguridad.UsuarioBloqueado(ReglasIngreso.MinutosRestantes(usuario.BloqueadoHastaUtc!.Value, ahoraUtc)));

        if (hasher.Verificar(usuario.ClaveHash, cambio.ClaveActual) == ResultadoVerificacionClave.Incorrecta)
            return await RegistrarFalloAsync(cambio, ahoraUtc, ct);

        if (hasher.Verificar(usuario.ClaveHash, cambio.ClaveNueva) != ResultadoVerificacionClave.Incorrecta)
            return Result<ClaveCambiada>.Failure(Errors.Seguridad.ClaveIgualActual);

        // El hash se calcula antes de abrir la transacción: es lento a propósito.
        var hashNuevo = hasher.Hashear(cambio.ClaveNueva);
        var guardado = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await bloqueo.BloquearAsync(token);
            // Solo si el usuario sigue como cuando se verificó la clave: un reseteo o un cambio desde otra sesión que
            // se metió en el medio cambió el stamp y gana (y esta sesión ya quedó cerrada).
            if (!await usuarioRepository.GuardarClaveAsync(new GuardadoClaveCommand(
                    cambio.UsuarioId, hashNuevo, false, cambio.UsuarioId, usuario.SecurityStamp), token))
                return Result.Failure(Errors.Seguridad.SesionInvalida);

            await usuarioRepository.InvalidarSesionesAsync(cambio.UsuarioId, cambio.SesionId, token);
            await RegistrarAsync(cambio, TiposEventoSeguridad.CambioClave, null, token);
            return Result.Success();
        }, ct);
        if (!guardado.IsSuccess)
            return guardado.ToFailure<ClaveCambiada>();

        // El SecurityStamp cambió: el token que trajo este request ya no vale y se entrega uno nuevo para la misma sesión.
        var sesion = await sesionRepository.GetVigenteAsync(cambio.SesionId, ct);
        if (sesion is null)
            return Result<ClaveCambiada>.Failure(Errors.Seguridad.SesionInvalida);

        var acceso = emisorTokens.Emitir(sesion);
        return Result<ClaveCambiada>.Success(new ClaveCambiada(sesion, acceso.Token, acceso.ExpiraUtc));
    }

    // Fuera de la transacción, como en el login: el intento queda contado aunque la respuesta sea un error.
    private async Task<Result<ClaveCambiada>> RegistrarFalloAsync(CambioClaveCommand cambio, DateTime ahoraUtc, CancellationToken ct)
    {
        var quedoBloqueado = await sesionRepository.RegistrarIngresoFallidoAsync(
            cambio.UsuarioId, parametros.IntentosFallidosMaximos, ahoraUtc + parametros.DuracionBloqueo, ct);
        await RegistrarAsync(cambio, TiposEventoSeguridad.LoginFallido, DetalleClaveActualIncorrecta, ct);
        if (!quedoBloqueado)
            return Result<ClaveCambiada>.Failure(Errors.Seguridad.ClaveActualIncorrecta);

        await RegistrarAsync(cambio, TiposEventoSeguridad.Bloqueo, null, ct);
        return Result<ClaveCambiada>.Failure(
            Errors.Seguridad.UsuarioBloqueado((int)Math.Ceiling(parametros.DuracionBloqueo.TotalMinutes)));
    }

    // El actor es el propio usuario: ActorUserId queda vacío, igual que en el ingreso.
    private Task RegistrarAsync(CambioClaveCommand cambio, string tipo, string? detalle, CancellationToken ct) =>
        eventoRepository.RegistrarAsync(new EventoSeguridad(cambio.UsuarioId, tipo, null, detalle, cambio.Ip), ct);
}
