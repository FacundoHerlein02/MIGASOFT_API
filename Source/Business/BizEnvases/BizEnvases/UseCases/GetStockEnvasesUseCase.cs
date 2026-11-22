using BizCore.Interfaces;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;

namespace BizEnvases.UseCases;

public class GetStockEnvasesUseCase<TOutput>
{
    private readonly IEnvaseStockRepository _repository;
    private readonly IPresenter<EnvaseStockQueryResult, TOutput> _presenter;

    public GetStockEnvasesUseCase(
        IEnvaseStockRepository repository,
        IPresenter<EnvaseStockQueryResult, TOutput> presenter)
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
