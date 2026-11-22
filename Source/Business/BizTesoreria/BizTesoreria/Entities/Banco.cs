namespace BizTesoreria.Entities;

public class Banco
{
    public int Id { get; set; }

    public short? CodigoBCRA { get; set; }

    public string Descripcion { get; set; } = null!;

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }
}
