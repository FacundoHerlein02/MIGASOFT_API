using ApiWeb.Contracts.Clientes;
using FluentValidation;

namespace ApiWeb.Validators.Clientes;

public class AddClienteRequestValidator : AbstractValidator<AddClienteRequest>
{
    public AddClienteRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(r => r.UserId).GreaterThan(0).WithMessage("El usuario es obligatorio.");

        Include(new DatosClienteRequestValidator(timeProvider));

        When(r => r.CuentaCorriente is not null, () =>
            RuleFor(r => r.CuentaCorriente!).SetValidator(new CuentaCorrienteRequestValidator()));
    }
}
