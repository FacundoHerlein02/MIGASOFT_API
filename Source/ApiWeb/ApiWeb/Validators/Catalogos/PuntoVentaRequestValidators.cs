using ApiWeb.Contracts.Catalogos;
using FluentValidation;

namespace ApiWeb.Validators.Catalogos;

/// <summary>Reglas comunes del alta y la modificación.</summary>
public class DatosPuntoVentaRequestValidator : AbstractValidator<IDatosPuntoVentaRequest>
{
    // El mismo rango que CK_PuntoVenta_Numero.
    private const int NumeroMinimo = 1;
    private const int NumeroMaximo = 9999;

    public DatosPuntoVentaRequestValidator()
    {
        RuleFor(r => r.Numero).InclusiveBetween(NumeroMinimo, NumeroMaximo)
            .WithMessage($"El número del punto de venta va de {NumeroMinimo} a {NumeroMaximo}.");

        RuleFor(r => r.Descripcion)
            .NotEmpty().WithMessage("La descripción del punto de venta es obligatoria.")
            .MaximumLength(80).WithMessage("La descripción del punto de venta no debe superar los 80 caracteres.");
    }
}

public class AddPuntoVentaRequestValidator : AbstractValidator<AddPuntoVentaRequest>
{
    public AddPuntoVentaRequestValidator() => Include(new DatosPuntoVentaRequestValidator());
}

/// <summary>Sin "activo" no se adivina: tomarlo como false dejaría sin facturar a las sucursales que lo usan.</summary>
public class UpdatePuntoVentaRequestValidator : AbstractValidator<UpdatePuntoVentaRequest>
{
    public UpdatePuntoVentaRequestValidator()
    {
        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión del punto de venta. Recargá los datos e intentá de nuevo.");

        Include(new DatosPuntoVentaRequestValidator());

        RuleFor(r => r.Activo).NotNull().WithMessage("Falta indicar si el punto de venta está activo.");
    }
}
