using ApiWeb.Contracts.Seguridad;
using FluentValidation;

namespace ApiWeb.Validators.Seguridad;

/// <summary>Forma de la modificación. Sin versión no se puede detectar si otro usuario cambió el usuario.</summary>
public class UpdateUsuarioRequestValidator : AbstractValidator<UpdateUsuarioRequest>
{
    public UpdateUsuarioRequestValidator()
    {
        Include(new DatosUsuarioRequestValidator());

        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión del usuario. Recargá los datos e intentá de nuevo.");
    }
}
