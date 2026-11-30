using ApiWeb.Contracts.CuentasCorrientes;
using FluentValidation;

namespace ApiWeb.Validators.CuentasCorrientes;

/// <summary>Forma del alta. Que el cliente y la moneda existan lo valida el caso de uso.</summary>
public class AddCuentaCorrienteRequestValidator : AbstractValidator<AddCuentaCorrienteRequest>
{
    public AddCuentaCorrienteRequestValidator()
    {
        Include(new DatosCuentaCorrienteRequestValidator());

        RuleFor(r => r.ClienteId).GreaterThan(0).WithMessage("El cliente titular es obligatorio.");

        RuleFor(r => r.MonedaId).GreaterThan(0).WithMessage("La moneda es obligatoria.");
    }
}
