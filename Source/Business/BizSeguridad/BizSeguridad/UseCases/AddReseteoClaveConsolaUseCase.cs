using BizCore.Results;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>
/// Reseteo de clave desde la consola del servidor (resetear-clave): la recuperación cuando nadie puede entrar, por eso
/// no pide que haya un administrador. Es el mismo reseteo que hace un administrador, con SISTEMA como autor y quién
/// corrió el comando en el Detalle de la bitácora.
/// </summary>
public class AddReseteoClaveConsolaUseCase(ISesionRepository sesionRepository, AddReseteoClaveUseCase reseteo)
{
    public async Task<Result<ClaveTemporal>> ExecuteAsync(string nombreUsuario, string origen, CancellationToken ct)
    {
        var usuario = await sesionRepository.GetDatosIngresoAsync(nombreUsuario, ct);
        return usuario is null
            ? Result<ClaveTemporal>.Failure(Errors.Seguridad.UsuarioNoEncontrado)
            : await reseteo.ExecuteAsync(usuario.Id, UsuarioSistema.Id, null, origen, ct);
    }
}
