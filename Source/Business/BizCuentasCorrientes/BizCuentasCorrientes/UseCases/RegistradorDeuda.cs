using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Domain;
using BizCuentasCorrientes.Interfaces;

namespace BizCuentasCorrientes.UseCases;

/// <summary>
/// Servicio reutilizable, sin endpoint propio: carga una compra en una cuenta corriente. Lo llama la factura dentro de su
/// transacción, en dos pasos: autorizar antes de tomar el número y registrar las cuotas con el comprobante ya grabado.
/// </summary>
public class RegistradorDeuda(
    IClienteCuentaCorrienteRepository cuentas, IReferenciasCuentaCorriente referencias, ICuotaRepository cuotasRepository)
{
    /// <summary>
    /// Deja la cuenta bloqueada hasta el final de la transacción: otra compra en la misma cuenta, su baja o un cambio de
    /// límite esperan. Sin eso, dos ventas a la vez verían la misma deuda y juntas pasarían el límite.
    /// </summary>
    public async Task<Result> AutorizarAsync(CompraCuentaCorriente compra, CancellationToken ct)
    {
        await cuentas.BloquearAsync(compra.CuentaId, ct);

        var resultado = await cuentas.GetDetalleAsync(compra.CuentaId, ct);
        if (!resultado.IsSuccess)
            return Result.Failure(Errors.CuentasCorrientes.ReferenciaInexistente("la cuenta corriente", compra.CuentaId));

        var cuenta = resultado.Value!;
        var notificacion = new Notificacion();

        if (!cuenta.Activo)
            notificacion.Agregar(Errors.CuentasCorrientes.CuentaInactiva);

        if (cuenta.MonedaId != compra.MonedaId)
            notificacion.Agregar(Errors.CuentasCorrientes.CuentaDeOtraMoneda(cuenta.MonedaCodigo));

        if (compra.ClienteId != cuenta.ClienteId
            && !await referencias.EsAutorizadoHabilitadoAsync(compra.CuentaId, compra.ClienteId, ct))
            notificacion.Agregar(Errors.CuentasCorrientes.CompradorNoAutorizado);

        // El límite va aparte: el error dice cuánto queda disponible, y eso no se le muestra a quien no puede usar la cuenta.
        return notificacion.TieneErrores
            ? notificacion.ToFailure()
            : ReglasLimiteCredito.Validar(cuenta.LimiteCredito, cuenta.Deuda, compra.Deuda);
    }

    public Task RegistrarAsync(int userId, int comprobanteId, IReadOnlyList<Cuota> cuotas, CancellationToken ct) =>
        cuotasRepository.AddAsync(userId, comprobanteId, cuotas, ct);
}
