namespace BizDocumentos.Entities;

/// <summary>
/// Familia de tipos de documento (facturas de clientes, ajustes de stock...). Es el origen de un movimiento:
/// el kardex llega a ella por Documento → TipoComprobante → grupo. El <see cref="Codigo"/> es estable; la descripción puede cambiar.
/// </summary>
public class TipoComprobanteGrupo
{
    public int Id { get; init; }

    public required string Codigo { get; init; }

    public required string Descripcion { get; init; }

    public bool Activo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
