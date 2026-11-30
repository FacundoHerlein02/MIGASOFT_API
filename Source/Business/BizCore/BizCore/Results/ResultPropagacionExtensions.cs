namespace BizCore.Results;
/// <summary>Propagación de fallos entre Result de distinto tipo.</summary>
public static class ResultPropagacionExtensions
{
    /// <summary>
    /// Copia los errores de un fallo a un Result de otro tipo. Solo sobre fallos:
    /// sobre un Result exitoso lanza ArgumentException, porque no hay errores que copiar.
    /// </summary>
    public static Result<TOut> ToFailure<TOut>(this Result result) => Result<TOut>.Failure([.. result.Errors]);
}
