namespace BizListaPrecio.Entities;

public class ClienteListaPrecio
{
    public int Id { get; init; }

    public int ListaPrecioId { get; init; }

    public int ClienteId { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
