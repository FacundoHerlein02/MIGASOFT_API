using ApiWeb.Contracts.Envases;
using FluentValidation;

namespace ApiWeb.Validators.Envases;

/// <summary>Valida el lote: al menos un movimiento y la forma de cada uno.</summary>
public class AddMovimientosKardexRequestValidator : AbstractValidator<AddMovimientosKardexRequest>
{
    public AddMovimientosKardexRequestValidator(IValidator<MovimientoKardexRequest> itemValidator)
    {
        RuleFor(x => x.Movimientos)
            .NotEmpty().WithMessage("El movimiento debe tener al menos un ítem.");

        RuleForEach(x => x.Movimientos).NotNull().WithMessage("Hay un movimiento vacío.").SetValidator(itemValidator);
    }
}
