using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;

namespace BizCuentasCorrientes.UseCases;

/// <summary>
/// Autoriza a un cliente a comprar con la cuenta corriente de otro. El autorizado es el deudor de lo que compra
/// y el titular responde por esa deuda. Devuelve el detalle con el RowVersion, para que la UI pueda seguir editando.
/// </summary>
public class AddAutorizadoCuentaCorrienteUseCase(
    IClienteCuentaCorrienteRepository cuentaCorrienteRepository,
    IAutorizadoCuentaCorrienteRepository autorizadoRepository,
    IReferenciasCuentaCorriente referencias)
{
    public async Task<Result<AutorizadoDetalle>> ExecuteAsync(AltaAutorizadoCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<AutorizadoDetalle>.Failure(Errors.Generales.UsuarioRequerido);

        // Sin cuenta no hay nada que validar: 404 directo.
        var cuenta = await cuentaCorrienteRepository.GetDetalleAsync(comando.CuentaId, ct);
        if (!cuenta.IsSuccess)
            return cuenta.ToFailure<AutorizadoDetalle>();

        // Validaciones independientes: se acumulan para devolver todos los errores juntos.
        var notificacion = new Notificacion();

        if (!await referencias.ExisteClienteAsync(comando.ClienteId, ct))
            notificacion.Agregar(Errors.CuentasCorrientes.ReferenciaInexistente("el cliente", comando.ClienteId));

        // No se sabe quién compró: no hay a quién reclamarle la deuda.
        if (await referencias.EsConsumidorFinalAsync(comando.ClienteId, ct))
            notificacion.Agregar(Errors.CuentasCorrientes.ConsumidorFinal);

        if (comando.ClienteId == cuenta.Value!.ClienteId)
            notificacion.Agregar(Errors.CuentasCorrientes.AutorizadoEsTitular);

        // Otro usuario pudo autorizarlo mientras se completaba el alta.
        if (await referencias.EsAutorizadoAsync(comando.CuentaId, comando.ClienteId, ct))
            notificacion.Agregar(Errors.CuentasCorrientes.AutorizadoDuplicado);

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<AutorizadoDetalle>();

        // Si dos altas iguales llegan a la vez, el índice único frena la segunda y el repositorio devuelve 409.
        var alta = await autorizadoRepository.AddAsync(comando.UserId, new ClienteCuentaCorrienteAutorizado
        {
            ClienteCuentaCorrienteId = comando.CuentaId,
            ClienteId = comando.ClienteId,
            Observaciones = comando.Observaciones,
            Activo = true
        }, ct);

        return alta.IsSuccess
            ? await autorizadoRepository.GetDetalleAsync(comando.CuentaId, alta.Value!.Id, ct)
            : alta.ToFailure<AutorizadoDetalle>();
    }
}
