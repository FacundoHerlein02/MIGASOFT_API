using BizCore.Interfaces;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;

namespace BizEnvases.UseCases;

public class GetEnvaseKardexMovimientosUseCase<TOutput>
{
    private readonly IEnvaseKardexRepository _repository;
    private readonly IPresenter<EnvaseKardexMovimientosQueryResult, TOutput> _presenter;
    public GetEnvaseKardexMovimientosUseCase(IEnvaseKardexRepository repository
        , IPresenter<EnvaseKardexMovimientosQueryResult, TOutput> presenter)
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
