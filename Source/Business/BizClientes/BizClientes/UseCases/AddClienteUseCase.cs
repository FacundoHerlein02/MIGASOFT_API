using BizClientes.Commands;
using BizClientes.Domain;
using BizClientes.Entities;
using BizClientes.Interfaces;
using BizCore.Interfaces;
using BizCore.Results;
using BizCore.Validations;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;

namespace BizClientes.UseCases;

/// <summary>
/// Alta de un cliente con sus direcciones, sus contactos y, opcionalmente, su cuenta corriente,
/// todo en una única transacción.
/// </summary>
public class AddClienteUseCase(
    IUnitOfWork unitOfWork,
    IClienteRepository clienteRepository,
    IReferenciasCliente referencias,
    IClienteCuentaCorrienteRepository cuentaCorrienteRepository)
{
    public async Task<Result<Cliente>> ExecuteAsync(AltaClienteCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<Cliente>.Failure(Errors.Clientes.UsuarioRequerido);

        // Normaliza antes de buscar duplicados, para comparar igual que lo guardado.
        var cliente = comando.Cliente;
        cliente.Codigo = cliente.Codigo.Trim();
        cliente.CUIT = Cuit.Normalizar(cliente.CUIT);

        // Validaciones independientes: se acumulan para devolver todos los errores juntos.
        var notificacion = new Notificacion();

        // El formato de cada tipo de contacto decide cómo se valida y normaliza su valor.
        var tiposContacto = (await referencias.ObtenerTiposContactoAsync(
                comando.Contactos.Select(c => c.TipoContactoId), ct))
            .ToDictionary(t => t.Id);

        notificacion.Agregar(ReglasCliente.PrepararDetalle(comando.Direcciones, comando.Contactos, tiposContacto));

        // En el alta no hay cliente propio que excluir: cualquier coincidencia es un duplicado.
        if (await referencias.ExisteCuitAsync(cliente.CUIT, excluirClienteId: null, ct))
            notificacion.Agregar(Errors.Clientes.CuitDuplicado);

        if (await referencias.ExisteCodigoAsync(cliente.Codigo, excluirClienteId: null, ct))
            notificacion.Agregar(Errors.Clientes.CodigoDuplicado);

        foreach (var referencia in await referencias.BuscarInexistentesAsync(
                     cliente.CategoriaIVAId, comando.Direcciones, comando.CuentaCorriente?.MonedaId, ct))
            notificacion.Agregar(Errors.Clientes.ReferenciaInexistente(referencia.Campo, referencia.Id));

        if (cliente.EsConsumidorFinal)
            notificacion.Agregar(ReglasCliente.ValidarConsumidorFinal(
                await referencias.GetCodigoCategoriaIvaAsync(cliente.CategoriaIVAId, ct),
                conCuenta: comando.CuentaCorriente is not null,
                hayOtro: await referencias.ExisteConsumidorFinalAsync(excluirClienteId: null, ct)));

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<Cliente>();

        // Escritura atómica: si falla la cuenta corriente, también se deshace el alta del cliente.
        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var alta = await clienteRepository.AddAsync(
                comando.UserId, cliente, comando.Direcciones, comando.Contactos, token);

            // Si el alta falló o no se pidió cuenta corriente, no hay nada más que hacer.
            if (!alta.IsSuccess || comando.CuentaCorriente is null)
                return alta;

            var cuenta = await cuentaCorrienteRepository.AddAsync(comando.UserId, new ClienteCuentaCorriente
            {
                ClienteId = alta.Value!.Id,
                MonedaId = comando.CuentaCorriente.MonedaId,
                LimiteCredito = comando.CuentaCorriente.LimiteCredito,
                Observaciones = comando.CuentaCorriente.Observaciones,
                Activo = true
            }, token);

            return cuenta.IsSuccess ? alta : cuenta.ToFailure<Cliente>();
        }, ct);
    }
}
