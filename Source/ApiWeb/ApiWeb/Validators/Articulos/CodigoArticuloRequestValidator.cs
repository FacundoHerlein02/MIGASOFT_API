using ApiWeb.Contracts.Articulos;
using FluentValidation;

namespace ApiWeb.Validators.Articulos;

/// <summary>Forma de cada código del artículo. Que no esté repetido ni lo use otro artículo lo decide el caso de uso.</summary>
public class CodigoArticuloRequestValidator : AbstractValidator<CodigoArticuloRequest>
{
    public CodigoArticuloRequestValidator()
    {
        RuleFor(c => c.Id).GreaterThan(0).When(c => c.Id.HasValue).WithMessage("El Id del código no es válido.");

        RuleFor(c => c.Codigo)
            .NotEmpty().WithMessage("El código de barras es obligatorio.")
            .MaximumLength(100).WithMessage("El código de barras no debe superar los 100 caracteres.");
    }
}
