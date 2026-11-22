namespace BizListaPrecio.Entities;

public class ListaPrecio
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public int MonedaId { get; set; }

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    /// <summary>Versión de la fila para concurrencia optimista. La genera SQL Server; la UI la recibe en el GET y la devuelve al modificar.</summary>
    public byte[] RowVersion { get; set; } = [];
}
