using ApiWeb.Contracts.Envases;
using BizCore.Interfaces;
using BizEnvases.QueryResults;

namespace ApiWeb.Presenters.Envases;

public class EnvaseStockPresenter : IPresenter<EnvaseStockQueryResult, EnvaseStockDTO>
{
    public IEnumerable<EnvaseStockDTO> Present(IEnumerable<EnvaseStockQueryResult> data)
    {
        return data.Select(x => new EnvaseStockDTO
        {
            Id = x.Id,
            SucursalId = x.SucursalId,
            Sucursal = x.Sucursal,
            EnvaseId = x.EnvaseId,
            Codigo = x.Codigo,
            Envase = x.Envase,
            Stock = x.Stock
        });
    }
}
