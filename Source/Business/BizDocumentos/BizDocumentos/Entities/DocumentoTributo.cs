namespace BizDocumentos.Entities;

/// <summary>
/// Un tributo de un documento (menos el IVA) en una provincia, congelado al emitir. Cuelga de Documento para que lo
/// compartan ventas y compras. Solo inserción.
/// </summary>
public class DocumentoTributo
{
    public int Id { get; init; }

    public int DocumentoId { get; init; }

    public int TipoTributoId { get; init; }

    /// <summary>Null = tributo nacional.</summary>
    public int? ProvinciaId { get; init; }

    public required string Descripcion { get; init; }

    public decimal BaseImponible { get; init; }

    public decimal Alicuota { get; init; }

    public decimal Importe { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }
}
