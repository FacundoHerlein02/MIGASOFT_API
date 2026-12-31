using ApiWeb.Contracts.Facturacion;
using FluentValidation;

namespace ApiWeb.Validators.Facturacion;

public class AddPlanFinanciacionRequestValidator : AbstractValidator<AddPlanFinanciacionRequest>
{
    private const int CuotasMaximas = 60;

    // Frena el error de tipeo más caro: cargar 15 en lugar de 1.15 cobraría 15 veces el importe.
    private const int CoeficienteMaximo = 10;

    public AddPlanFinanciacionRequestValidator()
    {
        RuleFor(r => r.Descripcion).DescripcionPlanValida();

        RuleFor(r => r.CantidadCuotas).InclusiveBetween(1, CuotasMaximas)
            .WithMessage($"La cantidad de cuotas va de 1 a {CuotasMaximas}.");

        // Sin coeficiente no se asume 1: sería vender sin interés. Con más decimales, SQL redondearía sin avisar.
        RuleFor(r => r.Coeficiente).Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("El coeficiente es obligatorio. Sin interés es 1.")
            .InclusiveBetween(1, CoeficienteMaximo)
            .WithMessage($"El coeficiente va de 1 (sin interés) a {CoeficienteMaximo}. Para un 15 % de interés es 1,15.")
            .PrecisionScale(9, 6, ignoreTrailingZeros: true).WithMessage("El coeficiente admite hasta 6 decimales.");
    }
}

public class UpdatePlanFinanciacionRequestValidator : AbstractValidator<UpdatePlanFinanciacionRequest>
{
    public UpdatePlanFinanciacionRequestValidator()
    {
        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión del plan. Recargá los datos e intentá de nuevo.");
        RuleFor(r => r.Descripcion).DescripcionPlanValida();
        RuleFor(r => r.Activo).NotNull().WithMessage("Falta indicar si el plan está activo.");
    }
}

/// <summary>Reglas que comparten el alta y la modificación de un plan.</summary>
internal static class PlanFinanciacionRequestRules
{
    public static void DescripcionPlanValida<T>(this IRuleBuilderInitial<T, string> regla) => regla
        .NotEmpty().WithMessage("La descripción del plan es obligatoria.")
        .MaximumLength(80).WithMessage("La descripción del plan no debe superar los 80 caracteres.");
}
