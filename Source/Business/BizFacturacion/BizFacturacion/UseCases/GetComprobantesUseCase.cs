using BizCore.Paginacion;
using BizCore.Results;
using BizFacturacion.Commands;
using BizFacturacion.Interfaces;
using BizFacturacion.QueryResults;

namespace BizFacturacion.UseCases;

/// <summary>Comprobantes paginados, con filtros por fecha, cliente, tipo y número.</summary>
public class GetComprobantesUseCase(IComprobanteRepository comprobantes)
{
    public async Task<Result<Pagina<ComprobanteResumen>>> ExecuteAsync(FiltroComprobantes filtro, CancellationToken ct)
    {
        var rangoValido = filtro.Desde is null || filtro.Hasta is null || filtro.Desde <= filtro.Hasta;

        return ReglasPaginacion.EsValida(filtro.NumeroPagina, filtro.TamanioPagina) && rangoValido
            ? Result<Pagina<ComprobanteResumen>>.Success(await comprobantes.GetPaginaAsync(filtro, ct))
            : Result<Pagina<ComprobanteResumen>>.Failure(Errors.Generales.ParametrosInvalidos);
    }
}
