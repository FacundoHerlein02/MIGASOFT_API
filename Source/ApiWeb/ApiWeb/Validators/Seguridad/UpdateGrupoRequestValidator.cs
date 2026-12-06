using ApiWeb.Contracts.Seguridad;
using FluentValidation;

namespace ApiWeb.Validators.Seguridad;

/// <summary>Forma de la modificación. Sin versión no se puede detectar si otro usuario cambió el grupo.</summary>
public class UpdateGrupoRequestValidator : AbstractValidator<UpdateGrupoRequest>
{
    public UpdateGrupoRequestValidator()
    {
        Include(new DatosGrupoRequestValidator());

        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión del grupo. Recargá los datos e intentá de nuevo.");
    }
}
