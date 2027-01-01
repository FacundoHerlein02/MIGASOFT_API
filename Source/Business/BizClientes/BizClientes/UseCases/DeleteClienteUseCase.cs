using BizClientes.Commands;
using BizClientes.Interfaces;
using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Interfaces;

namespace BizClientes.UseCases;

/// <summary>
/// Baja lógica del cliente y de todo su agregado (direcciones, contactos, cuentas corrientes y autorizados).
/// No se permite si el cliente le debe algo a la empresa (envases o cuenta corriente) ni si es el consumidor final de una sucursal.
/// </summary>
public class DeleteClienteUseCase(
    IUnitOfWork unitOfWork,
    IClienteRepository clienteRepository,
    IRestriccionesBajaCliente restricciones,
    IReferenciasCliente referencias,
    IClienteCuentaCorrienteRepository cuentaCorrienteRepository)
{
    public async Task<Result> ExecuteAsync(BajaClienteCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result.Failure(Errors.Clientes.UsuarioRequerido);

        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        // Se chequea aparte para distinguir 404 (no existe) de 409 (lo modificó otro usuario).
        if (!await clienteRepository.ExisteAsync(comando.ClienteId, ct))
            return Result.Failure(Errors.Clientes.NoEncontrado);

        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // La deuda se mira con las cuentas bloqueadas: si no, una venta en curso la agregaría después de mirarla.
            await cuentaCorrienteRepository.BloquearDeClienteAsync(comando.ClienteId, token);

            var impedimentos = await ValidarAsync(comando.ClienteId, token);
            if (!impedimentos.IsSuccess)
                return impedimentos;

            var baja = await clienteRepository.SoftDeleteAsync(
                comando.UserId, comando.ClienteId, comando.RowVersion, token);

            if (!baja.IsSuccess)
                return baja;

            await cuentaCorrienteRepository.SoftDeleteByClienteAsync(comando.UserId, comando.ClienteId, token);
            return Result.Success();
        }, ct);
    }

    /// <summary>Todos los motivos juntos, para que la UI los muestre de una vez.</summary>
    private async Task<Result> ValidarAsync(int clienteId, CancellationToken ct)
    {
        var notificacion = new Notificacion();

        if (await restricciones.TieneEnvasesAdeudadosAsync(clienteId, ct))
            notificacion.Agregar(Errors.Clientes.AdeudaEnvases);

        if (await restricciones.TieneDeudaPendienteAsync(clienteId, ct))
            notificacion.Agregar(Errors.Clientes.DeudaCuentaCorriente);

        if (await referencias.EsConsumidorFinalDeSucursalAsync(clienteId, ct))
            notificacion.Agregar(Errors.Clientes.ConsumidorFinalDeSucursal);

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }
}