using ApiWeb.Contracts.Catalogos;
using FluentValidation;

namespace ApiWeb.Validators.Catalogos;

public class UpdateSucursalRequestValidator : AbstractValidator<UpdateSucursalRequest>
{
    public UpdateSucursalRequestValidator()
    {
        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión de la sucursal. Recargá los datos e intentá de nuevo.");

        Include(new DatosSucursalRequestValidator());
    }
}
