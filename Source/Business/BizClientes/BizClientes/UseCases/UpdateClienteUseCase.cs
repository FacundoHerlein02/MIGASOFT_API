using BizClientes.Commands;
using BizClientes.Domain;
using BizClientes.Interfaces;
using BizClientes.QueryResults;
using BizCore.Interfaces;
using BizCore.Results;
using BizCore.Validations;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;

namespace BizClientes.UseCases;

/// <summary>
/// Modificación del agregado completo del cliente (datos, direcciones, contactos y cuentas corrientes)
/// en una transacción, protegida por el RowVersion del cliente. Devuelve el estado nuevo.
/// </summary>
public class UpdateClienteUseCase(
    IUnitOfWork unitOfWork,
    IClienteRepository clienteRepository,
    IReferenciasCliente referencias,
    IClienteCuentaCorrienteRepository cuentaCorrienteRepository)
{
    public async Task<Result<ClienteDetalle>> ExecuteAsync(ModificacionClienteCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<ClienteDetalle>.Failure(Errors.Clientes.UsuarioRequerido);

        var cliente = comando.Cliente;
        // Cada cuenta lleva su propia versión, porque también se edita desde el ABM de cuentas corrientes.
        if (cliente.RowVersion.Length == 0 || comando.CuentasCorrientes.Any(cc => cc.RowVersion.Length == 0))
            return Result<ClienteDetalle>.Failure(Errors.Generales.VersionRequerida);

        // Estado actual: dice qué filas son de este cliente. 404 si no existe o está borrado.
        var actual = await clienteRepository.GetDetalleAsync(cliente.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        // Normaliza antes de buscar duplicados, para comparar igual que lo guardado.
        cliente.Codigo = cliente.Codigo.Trim();
        cliente.CUIT = Cuit.Normalizar(cliente.CUIT);

        // Quien no manda la marca no la cambia: si no, una edición cualquiera la quitaría y no se podría vender sin datos.
        var eraConsumidorFinal = actual.Value!.Cliente.EsConsumidorFinal;
        cliente.EsConsumidorFinal = comando.EsConsumidorFinal ?? eraConsumidorFinal;

        var notificacion = new Notificacion();

        notificacion.Agregar(ReglasCliente.ValidarPertenencia(actual.Value,
            comando.Direcciones.Select(d => d.Id),
            comando.Contactos.Select(c => c.Id),
            comando.CuentasCorrientes.Select(cc => cc.Id)));

        var tiposContacto = (await referencias.ObtenerTiposContactoAsync(
                comando.Contactos.Select(c => c.TipoContactoId), ct))
            .ToDictionary(t => t.Id);

        notificacion.Agregar(ReglasCliente.PrepararDetalle(comando.Direcciones, comando.Contactos, tiposContacto));

        if (await referencias.ExisteCuitAsync(cliente.CUIT, cliente.EsConsumidorFinal, cliente.Id, ct))
            notificacion.Agregar(Errors.Clientes.CuitDuplicado);

        if (await referencias.ExisteCodigoAsync(cliente.Codigo, cliente.Id, ct))
            notificacion.Agregar(Errors.Clientes.CodigoDuplicado);

        // La moneda no se valida: en la modificación no se puede cambiar.
        foreach (var referencia in await referencias.BuscarInexistentesAsync(
                     cliente.CategoriaIVAId, comando.Direcciones, null, ct))
            notificacion.Agregar(Errors.Clientes.ReferenciaInexistente(referencia.Campo, referencia.Id));

        if (cliente.EsConsumidorFinal)
            notificacion.Agregar(ReglasCliente.ValidarConsumidorFinal(
                await referencias.GetCodigoCategoriaIvaAsync(cliente.CategoriaIVAId, ct),
                conCuenta: await referencias.TieneCuentaCorrienteAsync(cliente.Id, ct)));

        if (eraConsumidorFinal && !(cliente.EsConsumidorFinal && cliente.Activo)
            && await referencias.EsConsumidorFinalDeSucursalAsync(cliente.Id, ct))
            notificacion.Agregar(Errors.Clientes.ConsumidorFinalDeSucursal);

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<ClienteDetalle>();

        var guardado = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // El mismo orden que una venta a cuenta corriente (la cuenta y después el cliente): al revés se trabarían entre sí.
            if (comando.CuentasCorrientes.Count > 0)
                await cuentaCorrienteRepository.BloquearDeClienteAsync(cliente.Id, token);

            // Primero el cliente: si otro usuario lo modificó, falla acá y no se toca nada más.
            var modificacion = await clienteRepository.UpdateAsync(
                comando.UserId, cliente, comando.Direcciones, comando.Contactos, token);

            if (!modificacion.IsSuccess || comando.CuentasCorrientes.Count == 0)
                return modificacion;

            return await cuentaCorrienteRepository.UpdateAsync(comando.UserId,
                [.. comando.CuentasCorrientes.Select(cc => new ClienteCuentaCorriente
                {
                    Id = cc.Id,
                    ClienteId = cliente.Id,
                    LimiteCredito = cc.LimiteCredito,
                    Observaciones = cc.Observaciones,
                    Activo = cc.Activo,
                    RowVersion = cc.RowVersion
                })], token);
        }, ct);

        // La UI necesita el RowVersion nuevo y los Id de las filas insertadas para seguir editando.
        return guardado.IsSuccess
            ? await clienteRepository.GetDetalleAsync(cliente.Id, ct)
            : guardado.ToFailure<ClienteDetalle>();
    }
}