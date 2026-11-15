using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.UseCases
{
    public class GetEnvaseKardexMovimientosUseCase<TOutput>
    {
        private readonly IEnvaseKardexRepository _repository;
        private readonly IEnvasesPresenter<EnvaseKardexMovimientosQueryResult, TOutput> _presenter;
        public GetEnvaseKardexMovimientosUseCase(IEnvaseKardexRepository repository
            , IEnvasesPresenter<EnvaseKardexMovimientosQueryResult, TOutput> presenter)
        {
            _repository = repository;
            _presenter = presenter;
        }

        public async Task<IEnumerable<TOutput>> ExecuteAsync(int clienteId,CancellationToken ct)
        {
            var result = await _repository.GetAllMovimientosKardexAsync(clienteId, ct);
            return _presenter.Present(result);
        }
    }
}
