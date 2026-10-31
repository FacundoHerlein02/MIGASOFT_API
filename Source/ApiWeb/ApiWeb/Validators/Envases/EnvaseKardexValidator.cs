using BizEnvases.Entities;
using FluentValidation;

namespace ApiWeb.Validators.Envases
{
    public class EnvaseKardexValidator :AbstractValidator<EnvaseKardex>
    {
        public EnvaseKardexValidator(TimeProvider timeProvider)
        {
            //Permito el cliente en 0 para movimientos de ajustes
            
            RuleFor(dto => dto.IdEnvase)
                .GreaterThan(0).WithMessage("El ID del envase debe ser un número válido mayor que cero.");

            RuleFor(dto => dto.IdTipoMovimiento)
                .NotEmpty().WithMessage("El ID del tipo de movimiento debe ser válido.");                

            RuleFor(dto => dto.IdSucursal)
                .GreaterThan(0).WithMessage("El ID de la sucursal debe ser un número válido mayor que cero.");

            RuleFor(dto => dto.FechaMovimiento)
                .NotEmpty()
                    .WithMessage("La fecha de movimiento es obligatoria.")               
                .Must(fecha => fecha.Date <= timeProvider.GetLocalNow().Date)
                    .WithMessage("La fecha del movimiento no puede ser futura.");
            
            RuleFor(dto => dto.Cantidad)                
                .GreaterThan(0).WithMessage("La cantidad del movimiento debe ser un número válido mayor que cero.");

            RuleFor(dto => dto.Observaciones)
                .MaximumLength(255).WithMessage("Las observaciones del movimiento deben contener menos de 255 caracteres.");
                
        }
    }
}
