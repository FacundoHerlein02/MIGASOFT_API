using ApiWeb.Contracts.Envases;
using BizEnvases.Entities;
using FluentValidation;

namespace ApiWeb.Validators.Envases
{
    public class AddMovimientosKardexRequestValidator : AbstractValidator<AddMovimientosKardexRequest>
    {
        public AddMovimientosKardexRequestValidator(IValidator<EnvaseKardex> itemValidator)
        {
            RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("El usuario es obligatorio.");        

            RuleFor(x => x.Movimientos)
                .NotEmpty().WithMessage("El movimiento debe tener al menos un ítem.");

            RuleForEach(x => x.Movimientos).SetValidator(itemValidator);
        }
    }
}
