using ApiWeb.Contracts.Articulos;
using FluentValidation;

namespace ApiWeb.Validators.Articulos;

/// <summary>
/// Forma de la transferencia. Sucursales distintas y vigentes, artículos vigentes y sin repetir, y el stock del origen
/// los valida el caso de uso.
/// </summary>
public class AddTransferenciaStockRequestValidator : AbstractValidator<AddTransferenciaStockRequest>
{
    public AddTransferenciaStockRequestValidator()
    {
        RuleFor(r => r.UserId).GreaterThan(0).WithMessage("El usuario es obligatorio.");

        RuleFor(r => r.SucursalOrigenId).GreaterThan(0).WithMessage("La sucursal de origen es obligatoria.");

        RuleFor(r => r.SucursalDestinoId).GreaterThan(0).WithMessage("La sucursal de destino es obligatoria.");

        RuleFor(r => r.Observaciones)
            .MaximumLength(500).WithMessage("Las observaciones no deben superar los 500 caracteres.");

        RuleFor(r => r.Lineas).NotEmpty().WithMessage("La transferencia debe tener al menos un artículo.");

        RuleForEach(r => r.Lineas).SetValidator(new LineaStockRequestValidator());
    }
}
