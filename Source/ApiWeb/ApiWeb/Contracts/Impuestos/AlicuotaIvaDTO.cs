namespace ApiWeb.Contracts.Impuestos;

/// <summary>Alícuota de IVA. Alicuota es el porcentaje (21.00 = 21%).</summary>
public sealed record AlicuotaIvaDTO
{
    public required int Id { get; init; }
    public required string Descripcion { get; init; }
    public required decimal Alicuota { get; init; }
}
