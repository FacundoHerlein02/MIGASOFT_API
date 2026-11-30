using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Domain;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;

namespace BizCuentasCorrientes.UseCases;

/// <summary>
/// Clientes elegibles como titular en el alta: los que no tienen cuenta en la moneda elegida.
/// </summary>
public class BuscarClientesSinCuentaUseCase(IClienteCuentaCorrienteRepository cuentaCorrienteRepository)
{
    public async Task<Result<IReadOnlyList<ClienteSinCuenta>>> ExecuteAsync(
        BusquedaClientesSinCuentaCommand comando, CancellationToken ct)
    {
        if (comando.MonedaId <= 0 || !ReglasBusquedaCuentaCorriente.EsValida(comando.Texto, comando.Limite))
            return Result<IReadOnlyList<ClienteSinCuenta>>.Failure(Errors.Generales.ParametrosInvalidos);

        return Result<IReadOnlyList<ClienteSinCuenta>>.Success(await cuentaCorrienteRepository.BuscarClientesSinCuentaAsync(
            comando.MonedaId, comando.Texto.Trim(), comando.Limite, ct));
    }
}
