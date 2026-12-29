using ApiWeb.Contracts.Catalogos;
using FluentValidation;

namespace ApiWeb.Validators.Catalogos;

public class AddSucursalRequestValidator : AbstractValidator<AddSucursalRequest>
{
    public AddSucursalRequestValidator() => Include(new DatosSucursalRequestValidator());
}
