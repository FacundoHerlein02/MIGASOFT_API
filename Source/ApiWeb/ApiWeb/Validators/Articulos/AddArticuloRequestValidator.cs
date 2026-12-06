using ApiWeb.Contracts.Articulos;
using FluentValidation;

namespace ApiWeb.Validators.Articulos;

public class AddArticuloRequestValidator : AbstractValidator<AddArticuloRequest>
{
    public AddArticuloRequestValidator()
    {
        RuleFor(r => r.UserId).GreaterThan(0).WithMessage("El usuario es obligatorio.");

        Include(new DatosArticuloRequestValidator());
    }
}
