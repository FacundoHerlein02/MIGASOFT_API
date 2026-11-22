namespace BizCore.Results;

/// <summary>
/// Notification pattern: acumula los errores de validaciones independientes para devolverlos todos juntos,
/// así la UI muestra todo lo que está mal de una sola vez.
/// Usala solo antes de escribir; en las escrituras se corta en el primer error.
/// </summary>
public sealed class Notificacion
{
    private readonly List<AppError> _errores = [];

    public bool TieneErrores => _errores.Count > 0;

    public void Agregar(AppError error) => _errores.Add(error);

    /// <summary>Copia los errores de cualquier <see cref="Result"/>, sin importar su T. Si es exitoso, no agrega nada.</summary>
    public void Agregar(Result resultado) => _errores.AddRange(resultado.Errors);

    /// <summary>Convierte los errores acumulados en un fallo. Solo llamarla si <see cref="TieneErrores"/> es true.</summary>
    public Result<T> ToFailure<T>() => Result<T>.Failure([.. _errores]);

    /// <summary>Igual que <see cref="ToFailure{T}"/>, para operaciones que no devuelven valor.</summary>
    public Result ToFailure() => Result.Failure([.. _errores]);
}
