using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>
/// Renueva el token de acceso con un refresh token y lo rota: el que llegó queda usado y se entrega uno nuevo, con el
/// mismo tope de la sesión. Rotación estricta, sin ventana de gracia: si llega un token ya usado, alguien lo copió y
/// se revoca la sesión entera (el usuario legítimo vuelve a iniciar sesión).
/// </summary>
public class AddRenovacionSesionUseCase(
    ISesionRepository sesionRepository,
    IEventoSeguridadRepository eventoRepository,
    IEmisorTokens emisorTokens)
{
    public async Task<Result<SesionIniciada>> ExecuteAsync(RenovacionCommand renovacion, CancellationToken ct)
    {
        var hashAnterior = TokenRefresco.Hashear(renovacion.RefreshToken);
        var datos = await sesionRepository.GetDatosRenovacionAsync(hashAnterior, ct);
        if (datos is null)
            return Result<SesionIniciada>.Failure(Errors.Seguridad.SesionInvalida);

        if (datos.Usado)
            return await RevocarPorReusoAsync(datos, renovacion.Ip, ct);

        // La misma lectura que hace cada request: sesión abierta y sin vencer, y usuario activo.
        var sesion = await sesionRepository.GetVigenteAsync(datos.SesionId, ct);
        if (sesion is null)
            return Result<SesionIniciada>.Failure(Errors.Seguridad.SesionInvalida);

        var refreshNuevo = TokenRefresco.Generar();
        var rotado = await sesionRepository.RotarAsync(new RotacionSesionCommand(
            sesion.UsuarioId, sesion.SesionId, hashAnterior, TokenRefresco.Hashear(refreshNuevo), sesion.ExpiraUtc,
            renovacion.Ip, datos.Cliente), ct);

        if (!rotado)
        {
            // Entre la lectura y la rotación el token dejó de estar vigente. Si fue porque otra renovación lo usó, es
            // el mismo token presentado dos veces (reuso); si se cerró o venció la sesión, solo no vale.
            var actual = await sesionRepository.GetDatosRenovacionAsync(hashAnterior, ct);
            return actual?.Usado == true
                ? await RevocarPorReusoAsync(actual, renovacion.Ip, ct)
                : Result<SesionIniciada>.Failure(Errors.Seguridad.SesionInvalida);
        }

        var acceso = emisorTokens.Emitir(sesion);
        return Result<SesionIniciada>.Success(new SesionIniciada(sesion, acceso.Token, acceso.ExpiraUtc, refreshNuevo));
    }

    // Sin transacción: son dos escrituras independientes y las dos tienen que quedar aunque la respuesta sea un error.
    private async Task<Result<SesionIniciada>> RevocarPorReusoAsync(DatosRenovacion datos, string? ip, CancellationToken ct)
    {
        await sesionRepository.RevocarAsync(datos.SesionId, MotivosRevocacion.Reuso, ct);
        await eventoRepository.RegistrarAsync(new EventoSeguridad(datos.UsuarioId, TiposEventoSeguridad.ReusoToken, null, null, ip), ct);
        return Result<SesionIniciada>.Failure(Errors.Seguridad.SesionInvalida);
    }
}
