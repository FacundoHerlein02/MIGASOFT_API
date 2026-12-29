namespace ApiWeb.Contracts.ListasPrecio;

/// <summary>Lista de precios, sin sus precios.</summary>
public sealed record ListaPrecioDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }
    public required int MonedaId { get; init; }
    public required bool Activo { get; init; }

    /// <summary>La general de su moneda: da el precio al cliente sin lista y al artículo que no está en la elegida.</summary>
    public required bool EsPredeterminada { get; init; }

    public required byte[] RowVersion { get; init; }
}
