using ApiWeb.Contracts.Clientes;
using FluentValidation;

namespace ApiWeb.Validators.Clientes;

/// <summary>Forma de la cuenta corriente. Solo corre si la UI mandó el objeto.</summary>
public class CuentaCorrienteRequestValidator : AbstractValidator<CuentaCorrienteRequest>
{
    public CuentaCorrienteRequestValidator()
    {
        RuleFor(c => c.MonedaId).GreaterThan(0).WithMessage("La moneda es obligatoria.");

        RuleFor(c => c.LimiteCredito)
            .GreaterThanOrEqualTo(0).When(c => c.LimiteCredito.HasValue)
            .WithMessage("El límite de crédito no puede ser negativo.");

        RuleFor(c => c.Observaciones)
            .MaximumLength(200).WithMessage("Las observaciones no deben superar los 200 caracteres.");
    }
}
