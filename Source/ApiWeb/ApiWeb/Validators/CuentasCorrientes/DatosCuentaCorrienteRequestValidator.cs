using ApiWeb.Contracts.CuentasCorrientes;
using FluentValidation;

namespace ApiWeb.Validators.CuentasCorrientes;

/// <summary>Reglas comunes al alta y a la modificación. Se incluye con Include desde cada validador.</summary>
public class DatosCuentaCorrienteRequestValidator : AbstractValidator<IDatosCuentaCorrienteRequest>
{
    public DatosCuentaCorrienteRequestValidator()
    {
        RuleFor(r => r.LimiteCredito).LimiteCreditoValido();

        RuleFor(r => r.Observaciones)
            .MaximumLength(200).WithMessage("Las observaciones no deben superar los 200 caracteres.");
    }
}
