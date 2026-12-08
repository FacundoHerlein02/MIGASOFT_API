using ApiWeb.Contracts.Seguridad;
using BizSeguridad.Domain;
using FluentValidation;

namespace ApiWeb.Validators.Seguridad;

/// <summary>
/// Solo forma y tope: la política de clave no se aplica al login (la clave ya existe). El tope evita hashear textos enormes.
/// </summary>
public class AddSesionRequestValidator : AbstractValidator<AddSesionRequest>
{
    // Un carácter puede ocupar dos posiciones UTF-16 (emojis): el tope de la política, medido en UTF-16.
    private const int LargoMaximoClave = PoliticaClave.LongitudMaxima * 2;
    private const int LargoMaximoNombreUsuario = 100;
    private const int LargoMaximoCliente = 100;

    public AddSesionRequestValidator()
    {
        RuleFor(r => r.NombreUsuario)
            .NotEmpty().WithMessage("El nombre de usuario es obligatorio.")
            .MaximumLength(LargoMaximoNombreUsuario).WithMessage($"El nombre de usuario no debe superar los {LargoMaximoNombreUsuario} caracteres.");

        RuleFor(r => r.Clave)
            .NotEmpty().WithMessage("La clave es obligatoria.")
            .MaximumLength(LargoMaximoClave).WithMessage($"La clave no debe superar los {PoliticaClave.LongitudMaxima} caracteres.");

        RuleFor(r => r.Cliente)
            .MaximumLength(LargoMaximoCliente).WithMessage($"El cliente no debe superar los {LargoMaximoCliente} caracteres.");
    }
}
