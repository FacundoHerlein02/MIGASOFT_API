using ApiWeb.Contracts.Catalogos;
using FluentValidation;

namespace ApiWeb.Validators.Catalogos;

public class UpdateSucursalRequestValidator : AbstractValidator<UpdateSucursalRequest>
{
    public UpdateSucursalRequestValidator() => Include(new DatosSucursalRequestValidator());
}
