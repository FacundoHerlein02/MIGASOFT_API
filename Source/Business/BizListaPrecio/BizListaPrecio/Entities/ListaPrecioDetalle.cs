namespace BizListaPrecio.Entities;

public class ListaPrecioDetalle
{
    public int Id { get; init; }

    public int ListaPrecioId { get; init; }

    public int ArticuloId { get; init; }

    public decimal Precio { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }

    /// <summary>Versión de la fila para concurrencia optimista. La genera SQL Server; la UI la recibe en el GET y la devuelve al modificar.</summary>
    public byte[] RowVersion { get; init; } = [];
}
