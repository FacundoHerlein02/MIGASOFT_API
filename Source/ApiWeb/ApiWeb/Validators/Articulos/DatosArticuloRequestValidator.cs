using ApiWeb.Contracts.Articulos;
using FluentValidation;

namespace ApiWeb.Validators.Articulos;

/// <summary>Reglas de forma comunes al alta y la modificación. Se incluye con Include(...).</summary>
public class DatosArticuloRequestValidator : AbstractValidator<IDatosArticuloRequest>
{
    public DatosArticuloRequestValidator()
    {
        RuleFor(r => r.Codigo)
            .NotEmpty().WithMessage("El código es obligatorio.")
            .MaximumLength(10).WithMessage("El código no debe superar los 10 caracteres.");

        RuleFor(r => r.Descripcion)
            .NotEmpty().WithMessage("La descripción es obligatoria.")
            .MaximumLength(120).WithMessage("La descripción no debe superar los 120 caracteres.");

        RuleFor(r => r.ArticuloTipoId)
            .NotEmpty().WithMessage("El tipo de artículo es obligatorio.")
            .Length(1).WithMessage("El tipo de artículo es una sola letra.");

        RuleFor(r => r.UnidadMedidaId).GreaterThan(0).WithMessage("La unidad de medida es obligatoria.");

        RuleFor(r => r.AlicuotaIVAId).GreaterThan(0).WithMessage("La alícuota de IVA es obligatoria.");

        RuleFor(r => r.TratamientoIVA)
            .Matches(@"^[GENgen]{1}\z").WithMessage("El tratamiento de IVA es G (gravado), E (exento) o N (no gravado).");

        RuleForEach(r => r.Codigos).NotNull().WithMessage("Hay un código vacío.").SetValidator(new CodigoArticuloRequestValidator());
    }
}
