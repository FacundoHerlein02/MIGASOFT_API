using ApiWeb.Contracts.Articulos;
using FluentValidation;

namespace ApiWeb.Validators.Articulos;

public class UpdateArticuloRequestValidator : AbstractValidator<UpdateArticuloRequest>
{
    public UpdateArticuloRequestValidator()
    {
        RuleFor(r => r.UserId).GreaterThan(0).WithMessage("El usuario es obligatorio.");

        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión del artículo. Recargá los datos e intentá de nuevo.");

        Include(new DatosArticuloRequestValidator());
    }
}
