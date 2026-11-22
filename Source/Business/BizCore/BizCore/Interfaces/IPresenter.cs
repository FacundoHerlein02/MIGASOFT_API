namespace BizCore.Interfaces;

public interface IPresenter<TInput, TOutput>
{
    IEnumerable<TOutput> Present(IEnumerable<TInput> data);
}
