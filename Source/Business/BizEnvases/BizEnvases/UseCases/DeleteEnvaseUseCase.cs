using BizCore.Interfaces;
using BizCore.Results;
using BizEnvases.Commands;
using BizEnvases.Entities;
using BizEnvases.Interfaces;

namespace BizEnvases.UseCases;

/// <summary>
/// Baja lógica de un envase. No se permite si todavía hay stock en alguna sucursal o si algún cliente lo adeuda:
/// esos envases existen físicamente y darlos de baja los dejaría sin forma de moverlos.
/// </summary>
public class DeleteEnvaseUseCase(
    IReadOnlyRepository<Envase, int> lecturaRepository,
    IEnvaseRepository envaseRepository,
    IReferenciasEnvase referencias)
{
    public async Task<Result> ExecuteAsync(BajaEnvaseCommand comando, CancellationToken ct)
    {
        // Llegan por la query string, sin FluentValidation: se validan acá.
        if (comando.UserId <= 0)
            return Result.Failure(Errors.Generales.UsuarioRequerido);

        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        // Se chequea aparte para distinguir 404 (no existe) de 409 (lo modificó otro usuario).
        var existente = await lecturaRepository.GetByIdAsync(comando.EnvaseId, ct);
        if (!existente.IsSuccess)
            return existente;

        // Se acumulan para que la UI muestre todos los motivos juntos.
        var notificacion = new Notificacion();

        if (await referencias.TieneStockAsync(comando.EnvaseId, ct))
            notificacion.Agregar(Errors.Envases.ConStock);

        if (await referencias.LoAdeudanClientesAsync(comando.EnvaseId, ct))
            notificacion.Agregar(Errors.Envases.AdeudadoPorClientes);

        if (notificacion.TieneErrores)
            return notificacion.ToFailure();

        return await envaseRepository.SoftDeleteAsync(comando.UserId, comando.EnvaseId, comando.RowVersion, ct);
    }
}
