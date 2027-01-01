using FluentValidation;

namespace ApiWeb.Validators.CuentasCorrientes;

/// <summary>El límite se carga desde el ABM de la cuenta y desde la ficha del cliente: la regla es una sola.</summary>
internal static class LimiteCreditoRules
{
    // Con más decimales, SQL redondearía sin avisar: el límite guardado no sería el que se cargó.
    public static void LimiteCreditoValido<T>(this IRuleBuilderInitial<T, decimal?> regla) => regla
        .GreaterThanOrEqualTo(0).WithMessage("El límite de crédito no puede ser negativo.")
        .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("El límite de crédito admite hasta 16 enteros y 2 decimales.");
}
