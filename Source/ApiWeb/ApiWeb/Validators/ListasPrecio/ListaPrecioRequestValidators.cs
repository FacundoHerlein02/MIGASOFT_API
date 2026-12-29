using ApiWeb.Contracts.ListasPrecio;
using FluentValidation;

namespace ApiWeb.Validators.ListasPrecio;

/// <summary>Reglas comunes del alta y la modificación.</summary>
public class DatosListaPrecioRequestValidator : AbstractValidator<IDatosListaPrecioRequest>
{
    public DatosListaPrecioRequestValidator()
    {
        RuleFor(r => r.Codigo)
            .NotEmpty().WithMessage("El código de la lista es obligatorio.")
            .MaximumLength(10).WithMessage("El código de la lista no debe superar los 10 caracteres.");

        RuleFor(r => r.Descripcion)
            .NotEmpty().WithMessage("La descripción de la lista es obligatoria.")
            .MaximumLength(50).WithMessage("La descripción de la lista no debe superar los 50 caracteres.");
    }
}

public class AddListaPrecioRequestValidator : AbstractValidator<AddListaPrecioRequest>
{
    public AddListaPrecioRequestValidator()
    {
        Include(new DatosListaPrecioRequestValidator());

        RuleFor(r => r.MonedaId).GreaterThan(0).WithMessage("La moneda es obligatoria.");
    }
}

/// <summary>Sin "activo" o "esPredeterminada" no se adivina: tomarlos como false cambiaría qué precio pagan los clientes.</summary>
public class UpdateListaPrecioRequestValidator : AbstractValidator<UpdateListaPrecioRequest>
{
    public UpdateListaPrecioRequestValidator()
    {
        RuleFor(r => r.RowVersion)
            .NotEmpty().WithMessage("Falta la versión de la lista. Recargá los datos e intentá de nuevo.");

        Include(new DatosListaPrecioRequestValidator());

        RuleFor(r => r.Activo).NotNull().WithMessage("Falta indicar si la lista está activa.");

        RuleFor(r => r.EsPredeterminada).NotNull().WithMessage("Falta indicar si la lista es la predeterminada.");
    }
}

public class AddListaClienteRequestValidator : AbstractValidator<AddListaClienteRequest>
{
    public AddListaClienteRequestValidator() =>
        RuleFor(r => r.ListaPrecioId).GreaterThan(0).WithMessage("La lista de precios es obligatoria.");
}
