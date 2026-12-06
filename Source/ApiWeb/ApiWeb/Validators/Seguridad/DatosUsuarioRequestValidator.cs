using ApiWeb.Contracts.Seguridad;
using FluentValidation;

namespace ApiWeb.Validators.Seguridad;

/// <summary>Reglas comunes al alta y a la modificación de un usuario. Se incluye con Include desde cada validador.</summary>
public class DatosUsuarioRequestValidator : AbstractValidator<IDatosUsuarioRequest>
{
    public DatosUsuarioRequestValidator()
    {
        RuleFor(r => r.UserId).GreaterThan(0).WithMessage("El usuario es obligatorio.");

        // El login: sin espacios ni caracteres que confundan al tipearlo.
        RuleFor(r => r.NombreUsuario)
            .NotEmpty().WithMessage("El nombre de usuario es obligatorio.")
            .Matches("^[A-Za-z0-9._-]{3,30}$")
            .WithMessage("El nombre de usuario lleva de 3 a 30 letras, números, punto, guion o guion bajo, sin espacios.");

        RuleFor(r => r.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(60).WithMessage("El nombre no debe superar los 60 caracteres.");

        RuleFor(r => r.Apellido)
            .NotEmpty().WithMessage("El apellido es obligatorio.")
            .MaximumLength(60).WithMessage("El apellido no debe superar los 60 caracteres.");

        RuleFor(r => r.Email)
            .MaximumLength(150).WithMessage("El email no debe superar los 150 caracteres.")
            .EmailAddress().WithMessage("El email no tiene un formato válido.")
            .When(r => !string.IsNullOrWhiteSpace(r.Email));

        RuleFor(r => r.GrupoIds).NotNull().WithMessage("Faltan los grupos (puede ser una lista vacía).");
        RuleForEach(r => r.GrupoIds).GreaterThan(0).WithMessage("Hay un grupo sin id.");

        RuleFor(r => r.Excepciones).NotNull().WithMessage("Faltan las excepciones (puede ser una lista vacía).");
        RuleForEach(r => r.Excepciones).ChildRules(e =>
            e.RuleFor(x => x.PermisoId).GreaterThan(0).WithMessage("Hay una excepción sin permiso."));
    }
}
