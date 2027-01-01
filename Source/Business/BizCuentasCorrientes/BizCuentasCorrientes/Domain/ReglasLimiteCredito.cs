using BizCore.Results;

namespace BizCuentasCorrientes.Domain;

/// <summary>Cuánto se puede deber en una cuenta. Límite null = sin límite: no se controla.</summary>
public static class ReglasLimiteCredito
{
    /// <summary>Cuánto queda para comprar. Nunca es negativo: el límite se puede bajar por debajo de lo que ya se debe.</summary>
    public static decimal? Disponible(decimal? limite, decimal deuda) => limite is { } tope ? Math.Max(0, tope - deuda) : null;

    /// <summary>La deuda de toda la cuenta más lo nuevo no supera el límite. Llegar justo está permitido.</summary>
    public static Result Validar(decimal? limite, decimal deuda, decimal importeNuevo) =>
        limite is { } tope && deuda + importeNuevo > tope
            ? Result.Failure(Errors.CuentasCorrientes.LimiteSuperado(deuda + importeNuevo - tope, Math.Max(0, tope - deuda)))
            : Result.Success();
}
