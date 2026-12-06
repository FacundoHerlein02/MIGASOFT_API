namespace BizArticulos.Entities;

/// <summary>
/// Código que identifica al artículo al leerlo (barras, QR). EsInterno = lo generó la empresa; si no, es el código
/// de fábrica del producto. Es único entre los códigos vigentes de todos los artículos.
/// </summary>
public class ArticuloCodigo
{
    public int Id { get; init; }

    public int ArticuloId { get; init; }

    public required string Codigo { get; init; }

    public bool EsInterno { get; init; }

    public bool Activo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
