using BizEnvases.QueryResults;
using DCEnvases.DTO;
using BizEnvases.Interfaces;
namespace DCEnvases.Presenters
{
    public class EnvaseStockPresenter : IEnvasesPresenter<EnvaseStockQueryResult, EnvaseStockDTO>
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
}
