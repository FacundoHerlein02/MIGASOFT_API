using ApiWeb.Contracts.Seguridad;
using BizSeguridad.Domain;
using FluentValidation;

namespace ApiWeb.Validators.Seguridad;

/// <summary>
/// Solo forma y tope: qué clave nueva se acepta lo decide PoliticaClave en el caso de uso. El tope evita hashear textos enormes.
/// </summary>
public class UpdateClaveRequestValidator : AbstractValidator<UpdateClaveRequest>
{
    // Un carácter puede ocupar dos posiciones UTF-16 (emojis): el tope de la política, medido en UTF-16.
    private const int LargoMaximoClave = PoliticaClave.LongitudMaxima * 2;

    public UpdateClaveRequestValidator()
    {
        RuleFor(r => r.ClaveActual)
            .NotEmpty().WithMessage("La clave actual es obligatoria.")
            .MaximumLength(LargoMaximoClave).WithMessage($"La clave actual no debe superar los {PoliticaClave.LongitudMaxima} caracteres.");

        RuleFor(r => r.ClaveNueva)
            .NotEmpty().WithMessage("La clave nueva es obligatoria.")
            .MaximumLength(LargoMaximoClave).WithMessage($"La clave nueva no debe superar los {PoliticaClave.LongitudMaxima} caracteres.");
    }
}
