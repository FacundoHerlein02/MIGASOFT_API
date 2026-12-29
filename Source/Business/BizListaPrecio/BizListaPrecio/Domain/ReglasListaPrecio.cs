using BizCore.Results;

namespace BizListaPrecio.Domain;

/// <summary>Reglas de las listas de precio que no necesitan la base.</summary>
public static class ReglasListaPrecio
{
    /// <summary>Tope de un lote: precios que se cargan o modifican, o artículos que se consultan, en un pedido.</summary>
    public const int MaximoPorLote = 200;

    /// <summary>
    /// Qué lista se usa en una venta. disponibles son las del cliente, activas y en la moneda de la venta.
    /// null = el cliente no tiene ninguna: se usa solo la predeterminada. Con varias y ninguna elegida no se adivina.
    /// </summary>
    public static Result<int?> Elegir(IReadOnlyCollection<int> disponibles, int? elegidaId)
    {
        if (elegidaId is { } id)
            return disponibles.Contains(id)
                ? Result<int?>.Success(id)
                : Result<int?>.Failure(Errors.ListasPrecio.ListaNoDisponible);

        return disponibles.Count switch
        {
            0 => Result<int?>.Success(null),
            1 => Result<int?>.Success(disponibles.Single()),
            _ => Result<int?>.Failure(Errors.ListasPrecio.ListaRequerida)
        };
    }
}
