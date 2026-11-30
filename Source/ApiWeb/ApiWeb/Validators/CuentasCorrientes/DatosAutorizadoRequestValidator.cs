using ApiWeb.Contracts.CuentasCorrientes;
using FluentValidation;

namespace ApiWeb.Validators.CuentasCorrientes;

/// <summary>Reglas comunes al alta y a la modificación de un autorizado. Se incluye con Include desde cada validador.</summary>
public class DatosAutorizadoRequestValidator : AbstractValidator<IDatosAutorizadoRequest>
{
    public DatosAutorizadoRequestValidator()
    {
        RuleFor(r => r.UserId).GreaterThan(0).WithMessage("El usuario es obligatorio.");

        RuleFor(r => r.Observaciones)
            .MaximumLength(200).WithMessage("Las observaciones no deben superar los 200 caracteres.");
    }
}
