using ApiWeb.Contracts.CuentasCorrientes;
using FluentValidation;

namespace ApiWeb.Validators.CuentasCorrientes;

/// <summary>Forma de la modificación. Sin versión no se puede detectar si otro usuario cambió la cuenta.</summary>
public class UpdateCuentaCorrienteRequestValidator : AbstractValidator<UpdateCuentaCorrienteRequest>
{
    public UpdateCuentaCorrienteRequestValidator()
    {
        Include(new DatosCuentaCorrienteRequestValidator());

        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión de la cuenta corriente. Recargá los datos e intentá de nuevo.");
    }
}
