using ApiWeb.Contracts.Clientes;
using FluentValidation;

namespace ApiWeb.Validators.Clientes;

public class UpdateClienteRequestValidator : AbstractValidator<UpdateClienteRequest>
{
    public UpdateClienteRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión del cliente. Recargá los datos e intentá de nuevo.");

        Include(new DatosClienteRequestValidator(timeProvider));

        RuleForEach(r => r.CuentasCorrientes)
            .NotNull().WithMessage("Hay una cuenta corriente vacía.")
            .SetValidator(new CuentaCorrienteModificacionRequestValidator());
    }
}