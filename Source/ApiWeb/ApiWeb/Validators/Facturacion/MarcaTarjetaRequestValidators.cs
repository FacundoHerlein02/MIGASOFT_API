using ApiWeb.Contracts.Facturacion;
using FluentValidation;

namespace ApiWeb.Validators.Facturacion;

public class AddMarcaTarjetaRequestValidator : AbstractValidator<AddMarcaTarjetaRequest>
{
    public AddMarcaTarjetaRequestValidator() => RuleFor(r => r.Descripcion).DescripcionMarcaValida();
}

public class UpdateMarcaTarjetaRequestValidator : AbstractValidator<UpdateMarcaTarjetaRequest>
{
    public UpdateMarcaTarjetaRequestValidator()
    {
        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión de la marca. Recargá los datos e intentá de nuevo.");
        RuleFor(r => r.Descripcion).DescripcionMarcaValida();
        RuleFor(r => r.Activo).NotNull().WithMessage("Falta indicar si la marca está activa.");
    }
}

/// <summary>Reglas que comparten el alta y la modificación de una marca.</summary>
internal static class MarcaTarjetaRequestRules
{
    public static void DescripcionMarcaValida<T>(this IRuleBuilderInitial<T, string> regla) => regla
        .NotEmpty().WithMessage("La descripción de la marca es obligatoria.")
        .MaximumLength(50).WithMessage("La descripción de la marca no debe superar los 50 caracteres.");
}
