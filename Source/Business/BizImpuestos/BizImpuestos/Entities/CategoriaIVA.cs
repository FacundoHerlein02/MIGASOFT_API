namespace BizImpuestos.Entities;

public class CategoriaIVA
{
    public int Id { get; init; }

    public required string Codigo { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>Condición de IVA del receptor para ARCA (WSFEv1, CondicionIVAReceptorId).</summary>
    public short CodigoArca { get; init; }

    /// <summary>Letra de la factura que recibe: A o B.</summary>
    public required string LetraFactura { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
