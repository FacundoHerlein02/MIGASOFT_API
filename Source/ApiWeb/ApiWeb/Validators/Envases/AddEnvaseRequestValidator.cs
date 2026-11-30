using ApiWeb.Contracts.Envases;
using FluentValidation;

namespace ApiWeb.Validators.Envases;

public class AddEnvaseRequestValidator : AbstractValidator<AddEnvaseRequest>
{
    public AddEnvaseRequestValidator() => Include(new DatosEnvaseRequestValidator());
}
