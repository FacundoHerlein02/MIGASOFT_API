namespace BizClientes.Entities;

public class Cliente
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public string CUIT { get; set; } = null!;

    public string RazonSocial { get; set; } = null!;

    public string? NombreFantasia { get; set; }

    public int CategoriaIVAId { get; set; }

    /// <summary>
    /// Cliente fijo para vender a quien no da sus datos. Puede haber varios: cada sucursal dice cuál usa. Su CUIT es el de la
    /// empresa y es interno: a ARCA se informa sin identificar.
    /// </summary>
    public bool EsConsumidorFinal { get; set; }

    public DateOnly? FechaNacimiento { get; set; }

    public string? Observaciones { get; set; }

    public bool Activo { get; set; } = true;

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
