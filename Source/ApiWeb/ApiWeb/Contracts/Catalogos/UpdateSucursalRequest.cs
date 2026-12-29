namespace ApiWeb.Contracts.Catalogos;

/// <summary>Estado final de una sucursal.</summary>
public sealed record UpdateSucursalRequest : IDatosSucursalRequest
{
    public string Codigo { get; init; } = string.Empty;

    public string Descripcion { get; init; } = string.Empty;

    /// <summary>Prefijo de su numeración interna. Solo cambia si la sucursal todavía no emitió ningún documento.</summary>
    public string Prefijo { get; init; } = string.Empty;
}
