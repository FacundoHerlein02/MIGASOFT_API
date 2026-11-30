namespace BizCuentasCorrientes.Entities;

public class ClienteCuentaCorriente
{
    public int Id { get; set; }

    public int ClienteId { get; set; }

    public int MonedaId { get; set; }

    public decimal? LimiteCredito { get; set; }

    public string? Observaciones { get; set; }

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    /// <summary>Versión para concurrencia optimista. La cuenta se edita desde su ABM y desde el PUT del cliente.</summary>
    public byte[] RowVersion { get; set; } = [];
}
