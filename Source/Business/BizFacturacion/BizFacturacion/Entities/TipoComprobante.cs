namespace BizFacturacion.Entities;

public class TipoComprobante
{
    public int Id { get; set; }

    public int TipoComprobanteGrupoId { get; set; }

    public string Codigo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public string? Abreviatura { get; set; }

    public int? CodigoARCA { get; set; }

    public string? Letra { get; set; }

    public string? Signo { get; set; }

    public string? ImpactoStock { get; set; }

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }
}
