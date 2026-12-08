using ApiWeb.Contracts.Envases;
using FluentValidation;

namespace ApiWeb.Validators.Envases;

/// <summary>Forma de cada movimiento del lote. Que el envase, la sucursal y el cliente existan lo valida el caso de uso.</summary>
public class MovimientoKardexRequestValidator : AbstractValidator<MovimientoKardexRequest>
{
    private const int LargoObservaciones = 255;

    public MovimientoKardexRequestValidator(TimeProvider timeProvider)
    {
        // null o 0 es un ajuste; un número negativo no es ningún cliente.
        RuleFor(m => m.ClienteId)
            .GreaterThanOrEqualTo(0).WithMessage("El ID del cliente no puede ser negativo. Para un ajuste, mandalo vacío o en 0.");

        RuleFor(m => m.EnvaseId)
            .GreaterThan(0).WithMessage("El ID del envase debe ser un número válido mayor que cero.");

        RuleFor(m => m.TipoMovimientoId)
            .NotEmpty().WithMessage("El ID del tipo de movimiento debe ser válido.")
            .Length(1).WithMessage("El tipo de movimiento es una sola letra.");

        RuleFor(m => m.SucursalId)
            .GreaterThan(0).WithMessage("El ID de la sucursal debe ser un número válido mayor que cero.");

        RuleFor(m => m.FechaMovimiento)
            .NotEmpty().WithMessage("La fecha de movimiento es obligatoria.")
            .Must(fecha => fecha.Date <= timeProvider.GetLocalNow().Date).WithMessage("La fecha del movimiento no puede ser futura.");

        RuleFor(m => m.Cantidad)
            .GreaterThan(0).WithMessage("La cantidad del movimiento debe ser un número válido mayor que cero.");

        RuleFor(m => m.Observaciones)
            .MaximumLength(LargoObservaciones)
            .WithMessage($"Las observaciones del movimiento no pueden superar los {LargoObservaciones} caracteres.");
    }
}
