using ApiWeb.Contracts.Envases;
using FluentValidation;

namespace ApiWeb.Validators.Envases;

/// <summary>Reglas comunes al alta y la modificación de un envase. Los largos son los de las columnas de Envase.</summary>
public class DatosEnvaseRequestValidator : AbstractValidator<IDatosEnvaseRequest>
{
    private const int LargoCodigo = 5;
    private const int LargoDescripcion = 50;

    public DatosEnvaseRequestValidator()
    {
        RuleFor(r => r.UserId).GreaterThan(0).WithMessage("El usuario es obligatorio.");

        RuleFor(r => r.Codigo)
            .NotEmpty().WithMessage("El envase debe tener un código.")
            .MaximumLength(LargoCodigo).WithMessage($"El código no puede superar los {LargoCodigo} caracteres.");

        RuleFor(r => r.Descripcion)
            .NotEmpty().WithMessage("El envase debe tener una descripción.")
            .MaximumLength(LargoDescripcion).WithMessage($"La descripción no puede superar los {LargoDescripcion} caracteres.");
    }
}
