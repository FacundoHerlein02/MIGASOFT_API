using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Domain;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;

namespace BizCuentasCorrientes.UseCases;

/// <summary>Búsqueda de cuentas corrientes por los datos del titular, con un tope de resultados.</summary>
public class BrowseCuentasCorrientesUseCase(IClienteCuentaCorrienteRepository cuentaCorrienteRepository)
{
    public async Task<Result<IReadOnlyList<CuentaCorrienteDetalle>>> ExecuteAsync(
        BusquedaCuentasCorrientesCommand comando, CancellationToken ct)
    {
        if (!ReglasBusquedaCuentaCorriente.EsValida(comando.Texto, comando.Limite))
            return Result<IReadOnlyList<CuentaCorrienteDetalle>>.Failure(Errors.Generales.ParametrosInvalidos);

        return Result<IReadOnlyList<CuentaCorrienteDetalle>>.Success(await cuentaCorrienteRepository.BrowseAsync(
            comando.Texto.Trim(), comando.MonedaId, comando.Limite, ct));
    }
}
