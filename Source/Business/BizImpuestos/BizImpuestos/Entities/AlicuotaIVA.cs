namespace BizImpuestos.Entities;

public class AlicuotaIVA
{
    public int Id { get; init; }

    /// <summary>Código de alícuota de ARCA (WSFEv1, AlicIva.Id): ARCA la identifica por código, no por porcentaje.</summary>
    public int CodigoArca { get; init; }

    public required string Descripcion { get; init; }

    public decimal Alicuota { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
