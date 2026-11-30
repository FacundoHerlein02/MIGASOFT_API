using ApiWeb.Contracts.CuentasCorrientes;
using FluentValidation;

namespace ApiWeb.Validators.CuentasCorrientes;

/// <summary>Forma del alta. Que el cliente exista, no sea el titular y no esté ya autorizado lo valida el caso de uso.</summary>
public class AddAutorizadoRequestValidator : AbstractValidator<AddAutorizadoRequest>
{
    public AddAutorizadoRequestValidator()
    {
        Include(new DatosAutorizadoRequestValidator());

        RuleFor(r => r.ClienteId).GreaterThan(0).WithMessage("El cliente a autorizar es obligatorio.");
    }
}
