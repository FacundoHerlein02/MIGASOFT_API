using ApiWeb.Contracts.Catalogos;
using FluentValidation;

namespace ApiWeb.Validators.Catalogos;

public class AddLocalidadRequestValidator : AbstractValidator<AddLocalidadRequest>
{
    public AddLocalidadRequestValidator()
    {
        RuleFor(r => r.ProvinciaId).GreaterThan(0).WithMessage("La provincia es obligatoria.");

        RuleFor(r => r.Nombre)
            .NotEmpty().WithMessage("El nombre de la localidad es obligatorio.")
            .MaximumLength(80).WithMessage("El nombre de la localidad no debe superar los 80 caracteres.");
    }
}
