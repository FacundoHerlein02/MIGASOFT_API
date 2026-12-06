using ApiWeb.Contracts.Articulos;
using FluentValidation;

namespace ApiWeb.Validators.Articulos;

/// <summary>Forma del ajuste. Tipo, sucursal y artículos vigentes, y artículos sin repetir, los valida el caso de uso.</summary>
public class AddAjusteStockRequestValidator : AbstractValidator<AddAjusteStockRequest>
{
    public AddAjusteStockRequestValidator()
    {
        RuleFor(r => r.UserId).GreaterThan(0).WithMessage("El usuario es obligatorio.");

        RuleFor(r => r.TipoComprobanteId).GreaterThan(0).WithMessage("El tipo de ajuste es obligatorio.");

        RuleFor(r => r.SucursalId).GreaterThan(0).WithMessage("La sucursal es obligatoria.");

        RuleFor(r => r.Observaciones)
            .MaximumLength(500).WithMessage("Las observaciones no deben superar los 500 caracteres.");

        RuleFor(r => r.Lineas).NotEmpty().WithMessage("El ajuste debe tener al menos un artículo.");

        RuleForEach(r => r.Lineas).SetValidator(new LineaStockRequestValidator());
    }
}
