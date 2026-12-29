namespace ApiWeb.Contracts.Catalogos;

/// <summary>Sucursal. Prefijo es el de la numeración interna de sus documentos.</summary>
public sealed record SucursalDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }
    public required string Prefijo { get; init; }
}
