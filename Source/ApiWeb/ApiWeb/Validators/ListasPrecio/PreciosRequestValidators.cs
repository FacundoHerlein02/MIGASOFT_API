using ApiWeb.Contracts.ListasPrecio;
using BizListaPrecio.Domain;
using FluentValidation;

namespace ApiWeb.Validators.ListasPrecio;

public class AddPreciosRequestValidator : AbstractValidator<AddPreciosRequest>
{
    public AddPreciosRequestValidator()
    {
        RuleFor(r => r.Precios).LoteValido(p => p.ArticuloId, "Hay un artículo repetido.");

        RuleForEach(r => r.Precios).NotNull().WithMessage("Hay un precio vacío.").ChildRules(p =>
        {
            p.RuleFor(x => x.ArticuloId).GreaterThan(0).WithMessage("El artículo es obligatorio.");
            p.RuleFor(x => x.Precio).PrecioValido();
        });
    }
}

public class UpdatePreciosRequestValidator : AbstractValidator<UpdatePreciosRequest>
{
    public UpdatePreciosRequestValidator()
    {
        RuleFor(r => r.Precios).LoteValido(p => p.DetalleId, "Hay un precio repetido.");

        RuleForEach(r => r.Precios).NotNull().WithMessage("Hay un precio vacío.").ChildRules(p =>
        {
            p.RuleFor(x => x.DetalleId).GreaterThan(0).WithMessage("Falta el id del precio.");
            p.RuleFor(x => x.Precio).PrecioValido();
            p.RuleFor(x => x.RowVersion)
                .NotEmpty().WithMessage("Falta la versión del precio. Recargá los datos e intentá de nuevo.");
        });
    }
}

/// <summary>Reglas que comparten la carga y la modificación de precios.</summary>
internal static class PreciosRequestRules
{
    /// <summary>Con al menos una fila, sin pasar el tope y sin repetidos. Las filas nulas las informa el RuleForEach.</summary>
    public static void LoteValido<T, TFila>(
        this IRuleBuilderInitial<T, IReadOnlyList<TFila>> regla, Func<TFila, int> clave, string mensajeRepetido) =>
        regla.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Falta indicar al menos un precio.")
            .Must(filas => filas.Count <= ReglasListaPrecio.MaximoPorLote)
            .WithMessage($"Se admiten hasta {ReglasListaPrecio.MaximoPorLote} precios por pedido.")
            .Must(filas => filas.Where(f => f is not null).GroupBy(clave).All(g => g.Count() == 1)).WithMessage(mensajeRepetido);

    /// <summary>Obligatorio (sin él no se asume 0) y con la forma de DECIMAL(18,4).</summary>
    public static void PrecioValido<T>(this IRuleBuilderInitial<T, decimal?> regla) =>
        regla.Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("El precio es obligatorio.")
            .GreaterThanOrEqualTo(0).WithMessage("El precio no puede ser negativo.")
            .PrecisionScale(18, 4, ignoreTrailingZeros: true).WithMessage("El precio admite hasta 14 enteros y 4 decimales.");
}
