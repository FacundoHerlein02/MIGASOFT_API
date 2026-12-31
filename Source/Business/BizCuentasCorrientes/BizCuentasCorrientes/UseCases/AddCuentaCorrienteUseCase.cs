using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;

namespace BizCuentasCorrientes.UseCases;

/// <summary>
/// Alta de una cuenta corriente para un cliente existente. Un cliente tiene como máximo una cuenta por moneda.
/// Devuelve el detalle con el RowVersion, para que la UI pueda seguir editando.
/// </summary>
public class AddCuentaCorrienteUseCase(
    IClienteCuentaCorrienteRepository cuentaCorrienteRepository,
    IReferenciasCuentaCorriente referencias)
{
    public async Task<Result<CuentaCorrienteDetalle>> ExecuteAsync(AltaCuentaCorrienteCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<CuentaCorrienteDetalle>.Failure(Errors.Generales.UsuarioRequerido);

        // Validaciones independientes: se acumulan para devolver todos los errores juntos.
        var notificacion = new Notificacion();

        if (!await referencias.ExisteClienteAsync(comando.ClienteId, ct))
            notificacion.Agregar(Errors.CuentasCorrientes.ReferenciaInexistente("el cliente", comando.ClienteId));

        // No se sabe quién compró: no hay a quién reclamarle la deuda.
        if (await referencias.EsConsumidorFinalAsync(comando.ClienteId, ct))
            notificacion.Agregar(Errors.CuentasCorrientes.ConsumidorFinal);

        if (!await referencias.ExisteMonedaAsync(comando.MonedaId, ct))
            notificacion.Agregar(Errors.CuentasCorrientes.ReferenciaInexistente("la moneda", comando.MonedaId));

        // La UI ya filtra estos clientes, pero otro usuario pudo crear la cuenta mientras se completaba el alta.
        if (await referencias.ExisteCuentaAsync(comando.ClienteId, comando.MonedaId, ct))
            notificacion.Agregar(Errors.CuentasCorrientes.CuentaDuplicada);

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<CuentaCorrienteDetalle>();

        // Si dos altas iguales llegan a la vez, el índice único frena la segunda y el repositorio devuelve 409.
        var alta = await cuentaCorrienteRepository.AddAsync(comando.UserId, new ClienteCuentaCorriente
        {
            ClienteId = comando.ClienteId,
            MonedaId = comando.MonedaId,
            LimiteCredito = comando.LimiteCredito,
            Observaciones = comando.Observaciones,
            Activo = true
        }, ct);

        return alta.IsSuccess
            ? await cuentaCorrienteRepository.GetDetalleAsync(alta.Value!.Id, ct)
            : alta.ToFailure<CuentaCorrienteDetalle>();
    }
}
