using ApiWeb.Contracts.Facturacion;
using BizListaPrecio.Domain;
using FluentValidation;

namespace ApiWeb.Validators.Facturacion;

/// <summary>Forma de la venta. Qué existe, qué se puede vender y si los pagos alcanzan lo decide el caso de uso.</summary>
public class AddFacturaRequestValidator : AbstractValidator<AddFacturaRequest>
{
    private const int PagosMaximos = 20;

    public AddFacturaRequestValidator()
    {
        RuleFor(r => r.ClaveEmision).NotEmpty().WithMessage("Falta la clave de emisión: un GUID nuevo por venta.");
        RuleFor(r => r.SucursalId).GreaterThan(0).WithMessage("La sucursal es obligatoria.");
        RuleFor(r => r.ClienteId).GreaterThan(0).WithMessage("El cliente no es válido.");
        RuleFor(r => r.ListaPrecioId).GreaterThan(0).WithMessage("La lista de precios no es válida.");
        RuleFor(r => r.CondicionVentaId).GreaterThan(0).WithMessage("La condición de venta es obligatoria.");

        RuleFor(r => r.Observaciones)
            .MaximumLength(500).WithMessage("Las observaciones no deben superar los 500 caracteres.");

        RuleFor(r => r.Receptor!).SetValidator(new ReceptorRequestValidator()).When(r => r.Receptor is not null);

        // Los artículos se consultan de una vez en las listas de precio: vale el mismo tope.
        RuleFor(r => r.Lineas)
            .NotEmpty().WithMessage("La venta debe tener al menos un artículo.")
            .Must(l => l is null || l.Count <= ReglasListaPrecio.MaximoPorLote)
            .WithMessage($"Se admiten hasta {ReglasListaPrecio.MaximoPorLote} artículos por venta.");
        RuleForEach(r => r.Lineas).NotNull().WithMessage("Hay un artículo vacío.").SetValidator(new LineaFacturaRequestValidator());

        // A cuenta corriente, los pagos son el anticipo, que es opcional.
        RuleFor(r => r.Pagos)
            .NotEmpty().When(r => r.CuentaCorriente is null, ApplyConditionTo.CurrentValidator).WithMessage("La venta debe tener al menos un pago.")
            .Must(p => p is null || p.Count <= PagosMaximos).WithMessage($"Se admiten hasta {PagosMaximos} pagos por venta.");
        RuleForEach(r => r.Pagos).NotNull().WithMessage("Hay un pago vacío.").SetValidator(new PagoFacturaRequestValidator());

        RuleFor(r => r.CuentaCorriente!).SetValidator(new CuentaCorrienteFacturaRequestValidator()).When(r => r.CuentaCorriente is not null);
    }
}

public class CuentaCorrienteFacturaRequestValidator : AbstractValidator<CuentaCorrienteFacturaRequest>
{
    public CuentaCorrienteFacturaRequestValidator()
    {
        RuleFor(c => c.CuentaCorrienteId).GreaterThan(0).WithMessage("La cuenta corriente es obligatoria.");

        RuleFor(c => c.Importe)
            .GreaterThan(0).WithMessage("El importe a financiar tiene que ser mayor a cero.")
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("El importe a financiar admite hasta 2 decimales.");

        RuleFor(c => c.CantidadCuotas).InclusiveBetween(1, AddPlanFinanciacionRequestValidator.CuotasMaximas)
            .WithMessage($"La cantidad de cuotas va de 1 a {AddPlanFinanciacionRequestValidator.CuotasMaximas}.");
    }
}

public class ReceptorRequestValidator : AbstractValidator<ReceptorRequest>
{
    public ReceptorRequestValidator()
    {
        RuleFor(r => r.Nombre)
            .NotEmpty().WithMessage("El nombre del comprador es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre del comprador no debe superar los 150 caracteres.");

        RuleFor(r => r.Dni).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El DNI del comprador es obligatorio.")
            .Matches(@"^[0-9]{7,8}\z").WithMessage("El DNI son 7 u 8 números, sin puntos.");
    }
}

public class LineaFacturaRequestValidator : AbstractValidator<LineaFacturaRequest>
{
    public LineaFacturaRequestValidator()
    {
        RuleFor(l => l.ArticuloId).GreaterThan(0).WithMessage("El artículo es obligatorio.");

        RuleFor(l => l.Cantidad)
            .GreaterThan(0).WithMessage("La cantidad tiene que ser mayor a cero.")
            .PrecisionScale(10, 4, ignoreTrailingZeros: true).WithMessage("La cantidad admite hasta 6 enteros y 4 decimales.");

        RuleFor(l => l.PrecioUnitario)
            .GreaterThan(0).WithMessage("El precio tiene que ser mayor a cero.")
            .PrecisionScale(18, 4, ignoreTrailingZeros: true).WithMessage("El precio admite hasta 14 enteros y 4 decimales.");

        RuleFor(l => l.DescuentoPorcentaje)
            .GreaterThanOrEqualTo(0).WithMessage("El descuento no puede ser negativo.")
            .LessThan(100).WithMessage("El descuento tiene que ser menor a 100 %.")
            .PrecisionScale(5, 2, ignoreTrailingZeros: true).WithMessage("El descuento admite hasta 2 decimales.");
    }
}

public class PagoFacturaRequestValidator : AbstractValidator<PagoFacturaRequest>
{
    public PagoFacturaRequestValidator()
    {
        RuleFor(p => p.TipoMedioPagoId).GreaterThan(0).WithMessage("El medio de pago es obligatorio.");

        RuleFor(p => p.Importe)
            .GreaterThan(0).WithMessage("El importe del pago tiene que ser mayor a cero.")
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("El importe del pago admite hasta 2 decimales.");

        RuleFor(p => p.MarcaTarjetaId).GreaterThan(0).WithMessage("La marca de tarjeta no es válida.");
        RuleFor(p => p.PlanFinanciacionId).GreaterThan(0).WithMessage("El plan de financiación no es válido.");

        RuleFor(p => p.NumeroReferencia)
            .MaximumLength(50).WithMessage("El número de referencia no debe superar los 50 caracteres.");
    }
}
