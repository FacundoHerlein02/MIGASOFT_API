namespace BizArticulos.Entities;

/// <summary>Stock actual de un artículo en una sucursal, en la unidad base del artículo. Nunca negativo.</summary>
public class ArticuloStock
{
    public int Id { get; init; }

    public int SucursalId { get; init; }

    public int ArticuloId { get; init; }

    public decimal Stock { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }
}
