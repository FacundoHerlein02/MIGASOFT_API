namespace ApiWeb.Contracts.ListasPrecio;

/// <summary>Precio que paga un cliente por un artículo y la lista de la que salió.</summary>
public sealed record PrecioClienteDTO
{
    public required int ArticuloId { get; init; }

    /// <summary>Sin IVA, por unidad base del artículo.</summary>
    public required decimal Precio { get; init; }

    public required int ListaPrecioId { get; init; }

    /// <summary>true si salió de la lista predeterminada de la moneda.</summary>
    public required bool EsPredeterminada { get; init; }
}
