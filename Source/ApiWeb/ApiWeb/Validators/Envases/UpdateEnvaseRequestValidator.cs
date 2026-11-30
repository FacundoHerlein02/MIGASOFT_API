using ApiWeb.Contracts.Envases;
using FluentValidation;

namespace ApiWeb.Validators.Envases;

/// <summary>La falta de RowVersion la informa el caso de uso con GEN_VERSION_REQUERIDA, igual que en clientes.</summary>
public class UpdateEnvaseRequestValidator : AbstractValidator<UpdateEnvaseRequest>
{
    public UpdateEnvaseRequestValidator() => Include(new DatosEnvaseRequestValidator());
}
