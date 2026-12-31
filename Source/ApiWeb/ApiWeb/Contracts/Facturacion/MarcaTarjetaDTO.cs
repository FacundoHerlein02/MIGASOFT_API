namespace ApiWeb.Contracts.Facturacion;

/// <summary>Marca de tarjeta. Inactiva no se ofrece para cobrar, y sus planes tampoco.</summary>
public sealed record MarcaTarjetaDTO
{
    public required int Id { get; init; }
    public required string Descripcion { get; init; }
    public required bool Activo { get; init; }

    /// <summary>Se devuelve tal cual al modificarla o darla de baja.</summary>
    public required byte[] RowVersion { get; init; }
}
