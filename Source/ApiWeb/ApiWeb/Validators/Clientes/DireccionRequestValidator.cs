using ApiWeb.Contracts.Clientes;
using FluentValidation;

namespace ApiWeb.Validators.Clientes;

public class DireccionRequestValidator : AbstractValidator<DireccionRequest>
{
    public DireccionRequestValidator()
    {
        RuleFor(d => d.Id).GreaterThan(0).When(d => d.Id.HasValue).WithMessage("El Id de la dirección no es válido.");
        RuleFor(d => d.TipoDireccionId).GreaterThan(0).WithMessage("El tipo de dirección es obligatorio.");
        RuleFor(d => d.LocalidadId).GreaterThan(0).WithMessage("La localidad es obligatoria.");

        RuleFor(d => d.Calle)
            .NotEmpty().WithMessage("La calle es obligatoria.")
            .MaximumLength(120).WithMessage("La calle no debe superar los 120 caracteres.");

        RuleFor(d => d.Numero)
            .NotEmpty().WithMessage("El número es obligatorio.")
            .MaximumLength(10).WithMessage("El número no debe superar los 10 caracteres.");

        RuleFor(d => d.CodigoPostal)
            .NotEmpty().WithMessage("El código postal es obligatorio.")
            .MaximumLength(10).WithMessage("El código postal no debe superar los 10 caracteres.");

        RuleFor(d => d.Piso).MaximumLength(5).WithMessage("El piso no debe superar los 5 caracteres.");
        RuleFor(d => d.Depto).MaximumLength(5).WithMessage("El departamento no debe superar los 5 caracteres.");
        RuleFor(d => d.Torre).MaximumLength(10).WithMessage("La torre no debe superar los 10 caracteres.");
        RuleFor(d => d.Sector).MaximumLength(10).WithMessage("El sector no debe superar los 10 caracteres.");
        RuleFor(d => d.Manzana).MaximumLength(10).WithMessage("La manzana no debe superar los 10 caracteres.");
        RuleFor(d => d.Observaciones).MaximumLength(200).WithMessage("Las observaciones no deben superar los 200 caracteres.");
    }
}
