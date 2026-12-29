namespace BizListaPrecio.Entities;

public class ListaPrecio
{
    public int Id { get; init; }

    public required string Codigo { get; init; }

    public required string Descripcion { get; init; }

    public required int MonedaId { get; init; }

    public required bool Activo { get; init; }

    /// <summary>La general de su moneda: da el precio al cliente sin lista y al artículo que no está en la elegida.</summary>
    public required bool EsPredeterminada { get; init; }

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
