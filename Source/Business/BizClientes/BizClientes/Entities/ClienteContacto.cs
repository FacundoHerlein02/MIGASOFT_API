namespace BizClientes.Entities;

public class ClienteContacto
{
    public int Id { get; set; }

    public int ClienteId { get; set; }

    public int TipoContactoId { get; set; }

    public string Valor { get; set; } = null!;

    public string ValorNormalizado { get; set; } = null!;

    public bool EsPrincipal { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }
}
