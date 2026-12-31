using ApiWeb.Contracts.Catalogos;
using FluentValidation;

namespace ApiWeb.Validators.Catalogos;

/// <summary>Reglas comunes al alta y a la modificación de una sucursal. Se incluye con Include desde cada validador.</summary>
public class DatosSucursalRequestValidator : AbstractValidator<IDatosSucursalRequest>
{
    public DatosSucursalRequestValidator()
    {
        RuleFor(r => r.Codigo)
            .NotEmpty().WithMessage("El código de la sucursal es obligatorio.")
            .MaximumLength(10).WithMessage("El código de la sucursal no debe superar los 10 caracteres.");

        RuleFor(r => r.Descripcion)
            .NotEmpty().WithMessage("La descripción de la sucursal es obligatoria.")
            .MaximumLength(150).WithMessage("La descripción de la sucursal no debe superar los 150 caracteres.");

        // Va delante del número de cada documento: sin guiones ni espacios, para que no se confunda con el separador.
        RuleFor(r => r.Prefijo)
            .NotEmpty().WithMessage("El prefijo de la sucursal es obligatorio.")
            .Matches(@"^[A-Z0-9]{1,10}\z").WithMessage("El prefijo lleva de 1 a 10 números o mayúsculas (p. ej. 0001).");
    }
}
