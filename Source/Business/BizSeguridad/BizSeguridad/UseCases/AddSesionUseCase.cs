using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>
/// Login. Usuario inexistente, clave incorrecta e inactivo responden lo mismo; el bloqueado se entera de cuánto le falta.
/// Los fallos quedan guardados aunque el login falle: el contador y la bitácora se escriben fuera de la transacción.
/// </summary>
public class AddSesionUseCase(
    IUnitOfWork unitOfWork,
    ISesionRepository sesionRepository,
    IEventoSeguridadRepository eventoRepository,
    IHasherClaves hasher,
    IEmisorTokens emisorTokens,
    ParametrosIngreso parametros,
    TimeProvider timeProvider)
{
    private const string DetalleBloqueado = "Usuario bloqueado.";
    private const string DetalleInactivo = "Usuario inactivo.";
    private const string DetalleCambioDuranteVerificacion = "El usuario cambió mientras se verificaba la clave.";

    public async Task<Result<SesionIniciada>> ExecuteAsync(IngresoCommand ingreso, CancellationToken ct)
    {
        var ahoraUtc = timeProvider.GetUtcNow().UtcDateTime;
        var usuario = await sesionRepository.GetDatosIngresoAsync(ingreso.NombreUsuario.Trim(), ct);

        if (usuario is null)
        {
            // Hashear cuesta lo mismo que verificar: un nombre inexistente tarda igual que uno real y no se delata.
            _ = hasher.Hashear(ingreso.Clave);
            await RegistrarAsync(null, TiposEventoSeguridad.LoginFallido, ingreso, null, ct);
            return Result<SesionIniciada>.Failure(Errors.Seguridad.CredencialesInvalidas);
        }

        // Bloqueado no se verifica la clave: si no, se podrían seguir probando claves durante el bloqueo.
        if (ReglasIngreso.EstaBloqueado(usuario.BloqueadoHastaUtc, ahoraUtc))
        {
            await RegistrarAsync(usuario.Id, TiposEventoSeguridad.LoginRechazado, ingreso, DetalleBloqueado, ct);
            return Result<SesionIniciada>.Failure(
                Errors.Seguridad.UsuarioBloqueado(ReglasIngreso.MinutosRestantes(usuario.BloqueadoHastaUtc!.Value, ahoraUtc)));
        }

        var verificacion = Verificar(usuario.ClaveHash, ingreso.Clave);
        if (verificacion == ResultadoVerificacionClave.Incorrecta)
            return await RegistrarFalloAsync(usuario.Id, ingreso, ahoraUtc, ct);

        if (!usuario.Activo)
        {
            await RegistrarAsync(usuario.Id, TiposEventoSeguridad.LoginRechazado, ingreso, DetalleInactivo, ct);
            return Result<SesionIniciada>.Failure(Errors.Seguridad.CredencialesInvalidas);
        }

        // El hash nuevo se calcula antes de abrir la transacción: es lento a propósito.
        var hashNuevo = verificacion == ResultadoVerificacionClave.CorrectaRehashear ? hasher.Hashear(ingreso.Clave) : null;
        var sesionId = Guid.NewGuid();
        var refreshToken = TokenRefresco.Generar();

        var apertura = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // Si mientras se verificaba la clave alguien la cambió, cerró las sesiones o lo bloquearon, no se entra:
            // si no, un ingreso con la clave vieja sobreviviría al cambio que justamente lo quería dejar afuera.
            if (!await sesionRepository.RegistrarIngresoAsync(usuario.Id, hashNuevo, usuario.SecurityStamp, token))
                return Result.Failure(Errors.Seguridad.CredencialesInvalidas);

            await sesionRepository.AbrirAsync(new AperturaSesionCommand(
                usuario.Id, sesionId, TokenRefresco.Hashear(refreshToken), ahoraUtc + parametros.DuracionSesion,
                ingreso.Ip, ingreso.Cliente), token);
            await RegistrarAsync(usuario.Id, TiposEventoSeguridad.LoginOk, ingreso, null, token);
            return Result.Success();
        }, ct);
        if (!apertura.IsSuccess)
        {
            // Solo falla si el usuario cambió en el medio. La transacción se deshizo: el rechazo se anota afuera, como los demás.
            await RegistrarAsync(usuario.Id, TiposEventoSeguridad.LoginRechazado, ingreso, DetalleCambioDuranteVerificacion, ct);
            return apertura.ToFailure<SesionIniciada>();
        }

        // Se lee como la va a leer cada request: así el login devuelve los mismos permisos que después se controlan.
        var sesion = await sesionRepository.GetVigenteAsync(sesionId, ct);
        if (sesion is null)
            return Result<SesionIniciada>.Failure(Errors.Seguridad.SesionInvalida);

        var acceso = emisorTokens.Emitir(sesion);
        return Result<SesionIniciada>.Success(new SesionIniciada(sesion, acceso.Token, acceso.ExpiraUtc, refreshToken));
    }

    private ResultadoVerificacionClave Verificar(string? claveHash, string clave)
    {
        if (claveHash is not null)
            return hasher.Verificar(claveHash, clave);

        // Sin clave asignada nunca entra, pero tarda lo mismo que una clave incorrecta.
        _ = hasher.Hashear(clave);
        return ResultadoVerificacionClave.Incorrecta;
    }

    private async Task<Result<SesionIniciada>> RegistrarFalloAsync(
        int usuarioId, IngresoCommand ingreso, DateTime ahoraUtc, CancellationToken ct)
    {
        var quedoBloqueado = await sesionRepository.RegistrarIngresoFallidoAsync(
            usuarioId, parametros.IntentosFallidosMaximos, ahoraUtc + parametros.DuracionBloqueo, ct);
        await RegistrarAsync(usuarioId, TiposEventoSeguridad.LoginFallido, ingreso, null, ct);
        if (!quedoBloqueado)
            return Result<SesionIniciada>.Failure(Errors.Seguridad.CredencialesInvalidas);

        await RegistrarAsync(usuarioId, TiposEventoSeguridad.Bloqueo, ingreso, null, ct);
        return Result<SesionIniciada>.Failure(
            Errors.Seguridad.UsuarioBloqueado((int)Math.Ceiling(parametros.DuracionBloqueo.TotalMinutes)));
    }

    // En el ingreso el actor es el propio usuario: ActorUserId queda vacío.
    private Task RegistrarAsync(int? usuarioId, string tipo, IngresoCommand ingreso, string? detalle, CancellationToken ct) =>
        eventoRepository.RegistrarAsync(new EventoSeguridad(usuarioId, tipo, null, detalle, ingreso.Ip), ct);
}
