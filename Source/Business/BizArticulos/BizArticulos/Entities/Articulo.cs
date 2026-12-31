namespace BizArticulos.Entities;

public class Articulo
{
    public int Id { get; init; }

    public required string Codigo { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>Tipo de artículo: 'P' producto, 'M' materia prima, 'I' insumo, 'S' servicio.</summary>
    public required string ArticuloTipoId { get; init; }

    /// <summary>Unidad base: el stock y el kardex del artículo viven siempre en esta unidad.</summary>
    public int UnidadMedidaId { get; init; }

    public bool ControlaStock { get; init; }

    public int AlicuotaIVAId { get; init; }

    /// <summary>Gravado, exento o no gravado (TratamientosIVA). Los dos últimos llevan siempre la alícuota de 0 %.</summary>
    public required string TratamientoIVA { get; init; }

    public bool Activo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }

    /// <summary>Versión de la fila para concurrencia optimista. La genera SQL Server; la UI la recibe en el GET y la devuelve al modificar.</summary>
    public byte[] RowVersion { get; init; } = [];
}
