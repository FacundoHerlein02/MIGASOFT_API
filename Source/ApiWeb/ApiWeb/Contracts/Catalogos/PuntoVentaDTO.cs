namespace ApiWeb.Contracts.Catalogos;

/// <summary>Punto de venta de ARCA: numera los comprobantes fiscales de las sucursales que lo usan.</summary>
public sealed record PuntoVentaDTO
{
    public required int Id { get; init; }
    public required int Numero { get; init; }
    public required string Descripcion { get; init; }
    public required bool Activo { get; init; }

    /// <summary>Se devuelve tal cual al modificarlo o darlo de baja.</summary>
    public required byte[] RowVersion { get; init; }
}
