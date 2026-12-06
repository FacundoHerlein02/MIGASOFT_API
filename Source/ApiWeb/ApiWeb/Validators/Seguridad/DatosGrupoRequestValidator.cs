using ApiWeb.Contracts.Seguridad;
using FluentValidation;

namespace ApiWeb.Validators.Seguridad;

/// <summary>Reglas comunes al alta y a la modificación de un grupo. Se incluye con Include desde cada validador.</summary>
public class DatosGrupoRequestValidator : AbstractValidator<IDatosGrupoRequest>
{
    public DatosGrupoRequestValidator()
    {
        RuleFor(r => r.UserId).GreaterThan(0).WithMessage("El usuario es obligatorio.");

        RuleFor(r => r.Nombre)
            .NotEmpty().WithMessage("El nombre del grupo es obligatorio.")
            .MaximumLength(60).WithMessage("El nombre del grupo no debe superar los 60 caracteres.");

        RuleFor(r => r.Descripcion)
            .MaximumLength(200).WithMessage("La descripción no debe superar los 200 caracteres.");

        RuleFor(r => r.PermisoIds).NotNull().WithMessage("Faltan los permisos (puede ser una lista vacía).");
        RuleForEach(r => r.PermisoIds).GreaterThan(0).WithMessage("Hay un permiso sin id.");
    }
}
