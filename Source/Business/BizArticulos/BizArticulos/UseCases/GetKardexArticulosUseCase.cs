using BizArticulos.Commands;
using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizCore.Paginacion;
using BizCore.Results;

namespace BizArticulos.UseCases;

/// <summary>Kardex general paginado, con filtros por artículo, sucursal, rango de fechas y tipo de comprobante.</summary>
public class GetKardexArticulosUseCase(IConsultasStockRepository consultas)
{
    public async Task<Result<Pagina<MovimientoKardex>>> ExecuteAsync(FiltroKardex filtro, CancellationToken ct)
    {
        var rangoValido = filtro.Desde is null || filtro.Hasta is null || filtro.Desde <= filtro.Hasta;

        return ReglasPaginacion.EsValida(filtro.NumeroPagina, filtro.TamanioPagina) && rangoValido
            ? Result<Pagina<MovimientoKardex>>.Success(await consultas.GetKardexAsync(filtro, ct))
            : Result<Pagina<MovimientoKardex>>.Failure(Errors.Generales.ParametrosInvalidos);
    }
}
