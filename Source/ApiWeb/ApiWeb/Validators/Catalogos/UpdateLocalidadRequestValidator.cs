using ApiWeb.Contracts.Catalogos;
using FluentValidation;

namespace ApiWeb.Validators.Catalogos;

/// <summary>Forma de la modificación. Sin "activo" no se adivina: tomarlo como false sacaría la localidad de las listas.</summary>
public class UpdateLocalidadRequestValidator : AbstractValidator<UpdateLocalidadRequest>
{
    public UpdateLocalidadRequestValidator()
    {
        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión de la localidad. Recargá los datos e intentá de nuevo.");

        RuleFor(r => r.Nombre)
            .NotEmpty().WithMessage("El nombre de la localidad es obligatorio.")
            .MaximumLength(80).WithMessage("El nombre de la localidad no debe superar los 80 caracteres.");

        RuleFor(r => r.Activo).NotNull().WithMessage("Falta indicar si la localidad está activa.");
    }
}
