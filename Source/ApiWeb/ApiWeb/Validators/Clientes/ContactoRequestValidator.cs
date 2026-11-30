using ApiWeb.Contracts.Clientes;
using FluentValidation;

namespace ApiWeb.Validators.Clientes;

/// <summary>Forma de cada contacto. La validación según el tipo (mail, teléfono) la hace el dominio.</summary>
public class ContactoRequestValidator : AbstractValidator<ContactoRequest>
{
    public ContactoRequestValidator()
    {
        RuleFor(d => d.Id).GreaterThan(0).When(d => d.Id.HasValue).WithMessage("El Id del contacto no es válido.");

        RuleFor(c => c.TipoContactoId).GreaterThan(0).WithMessage("El tipo de contacto es obligatorio.");

        RuleFor(c => c.Valor)
            .NotEmpty().WithMessage("El valor del contacto es obligatorio.")
            .MaximumLength(200).WithMessage("El valor del contacto no debe superar los 200 caracteres.");
    }
}
