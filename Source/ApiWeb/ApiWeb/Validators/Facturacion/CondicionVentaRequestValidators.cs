using ApiWeb.Contracts.Facturacion;
using FluentValidation;

namespace ApiWeb.Validators.Facturacion;

/// <summary>Sin el descuento no se adivina: tomarlo como 0 lo quitaría en silencio.</summary>
public class UpdateCondicionVentaRequestValidator : AbstractValidator<UpdateCondicionVentaRequest>
{
    public UpdateCondicionVentaRequestValidator()
    {
        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión de la condición de venta. Recargá los datos e intentá de nuevo.");

        // El mismo rango que CK_CondicionVenta_DescuentoPorcentaje. Con más decimales, SQL redondearía sin avisar.
        RuleFor(r => r.DescuentoPorcentaje).Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("El descuento es obligatorio.")
            .GreaterThanOrEqualTo(0).WithMessage("El descuento no puede ser negativo.")
            .LessThan(100).WithMessage("El descuento tiene que ser menor a 100.")
            .PrecisionScale(5, 2, ignoreTrailingZeros: true).WithMessage("El descuento admite hasta 2 decimales.");
    }
}
