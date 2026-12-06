using ApiWeb.Contracts.Articulos;
using FluentValidation;

namespace ApiWeb.Validators.Articulos;

/// <summary>Forma de una línea de un movimiento de stock (ajuste o transferencia).</summary>
public class LineaStockRequestValidator : AbstractValidator<LineaStockRequest>
{
    public LineaStockRequestValidator()
    {
        RuleFor(l => l.ArticuloId).GreaterThan(0).WithMessage("El artículo es obligatorio.");

        // DECIMAL(18,4) en la base: hasta 4 decimales.
        RuleFor(l => l.Cantidad)
            .GreaterThan(0).WithMessage("La cantidad tiene que ser mayor a cero.")
            .PrecisionScale(18, 4, ignoreTrailingZeros: true).WithMessage("La cantidad admite hasta 4 decimales.");
    }
}
