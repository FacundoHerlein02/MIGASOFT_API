namespace ApiWeb.Contracts.Impuestos;

/// <summary>Categoría de IVA de un cliente (p. ej. RI, Responsable Inscripto).</summary>
public sealed record CategoriaIvaDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }

    /// <summary>Letra de la factura que recibe un cliente de esta categoría: A o B.</summary>
    public required string LetraFactura { get; init; }
}
