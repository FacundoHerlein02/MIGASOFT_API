using ApiWeb.Contracts.Clientes;
using ApiWeb.Validators.CuentasCorrientes;
using FluentValidation;

namespace ApiWeb.Validators.Clientes;

/// <summary>Forma de una cuenta corriente a modificar.</summary>
public class CuentaCorrienteModificacionRequestValidator : AbstractValidator<CuentaCorrienteModificacionRequest>
{
    public CuentaCorrienteModificacionRequestValidator()
    {
        RuleFor(c => c.Id).GreaterThan(0).WithMessage("La cuenta corriente a modificar no es válida.");

        RuleFor(c => c.RowVersion)
            .NotEmpty().WithMessage("Falta la versión de la cuenta corriente. Recargá los datos e intentá de nuevo.");

        RuleFor(c => c.LimiteCredito).LimiteCreditoValido();

        RuleFor(c => c.Observaciones)
            .MaximumLength(200).WithMessage("Las observaciones no deben superar los 200 caracteres.");
    }
}