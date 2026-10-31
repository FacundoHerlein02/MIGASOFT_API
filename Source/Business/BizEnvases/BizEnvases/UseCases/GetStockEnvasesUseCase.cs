using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.UseCases
{
    public class GetStockEnvasesUseCase<TOutput>
    {
        private readonly IEnvaseStockRepository _repository;
        private readonly IEnvasesPresenter<EnvaseStockQueryResult, TOutput> _presenter;

        public GetStockEnvasesUseCase(
            IEnvaseStockRepository repository,
            IEnvasesPresenter<EnvaseStockQueryResult, TOutput> presenter)
        {
            _repository = repository;
            _presenter = presenter;
        }

        public async Task<IEnumerable<TOutput>> ExecuteAsync(int id, CancellationToken ct)
        {
            var result = await _repository.GetStockAsync(id,ct);
            return _presenter.Present(result);
        }
    }
}
