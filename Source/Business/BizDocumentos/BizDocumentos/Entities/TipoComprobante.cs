namespace BizDocumentos.Entities;

/// <summary>
/// Tipo de documento del sistema (factura, recibo, ajuste de stock, transferencia...). Define si el documento
/// afecta saldos (<see cref="Signo"/>) y en qué dirección mueve stock (<see cref="ImpactoStock"/>).
/// </summary>
public class TipoComprobante
{
    public int Id { get; init; }

    public int TipoComprobanteGrupoId { get; init; }

    public required string Codigo { get; init; }

    public required string Descripcion { get; init; }

    public string? Abreviatura { get; init; }

    /// <summary>Código de comprobante de ARCA (WSFE). Null = documento interno que no se declara.</summary>
    public int? CodigoARCA { get; init; }

    public string? Letra { get; init; }

    /// <summary>'D' suma deuda del cliente, 'C' la baja. Null = documento no financiero.</summary>
    public string? Signo { get; init; }

    /// <summary>'S' suma stock, 'R' lo resta. Null = no mueve stock.</summary>
    public string? ImpactoStock { get; init; }

    public bool Activo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
