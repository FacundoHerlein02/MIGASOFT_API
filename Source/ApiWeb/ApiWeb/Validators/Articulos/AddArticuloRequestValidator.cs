using ApiWeb.Contracts.Articulos;
using FluentValidation;

namespace ApiWeb.Validators.Articulos;

public class AddArticuloRequestValidator : AbstractValidator<AddArticuloRequest>
{
    public AddArticuloRequestValidator()
    {
        Include(new DatosArticuloRequestValidator());
    }
}
