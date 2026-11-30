using ApiWeb.Contracts.CuentasCorrientes;
using FluentValidation;

namespace ApiWeb.Validators.CuentasCorrientes;

/// <summary>Forma de la modificación. Sin versión no se puede detectar si otro usuario cambió el autorizado.</summary>
public class UpdateAutorizadoRequestValidator : AbstractValidator<UpdateAutorizadoRequest>
{
    public UpdateAutorizadoRequestValidator()
    {
        Include(new DatosAutorizadoRequestValidator());

        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión del autorizado. Recargá los datos e intentá de nuevo.");
    }
}
