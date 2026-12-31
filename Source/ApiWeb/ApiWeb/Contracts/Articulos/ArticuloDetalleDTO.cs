namespace ApiWeb.Contracts.Articulos;

/// <summary>Artículo con sus códigos vigentes, para el ABM. Sin campos de auditoría.</summary>
public sealed record ArticuloDetalleDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }
    public required string ArticuloTipoId { get; init; }
    public required int UnidadMedidaId { get; init; }
    public required bool ControlaStock { get; init; }
    public required int AlicuotaIVAId { get; init; }

    /// <summary>G gravado, E exento, N no gravado.</summary>
    public required string TratamientoIVA { get; init; }

    public required bool Activo { get; init; }

    /// <summary>Versión del artículo (base64 en el JSON). La UI la devuelve sin tocar en el PUT y en el DELETE.</summary>
    public required byte[] RowVersion { get; init; }

    public required IReadOnlyList<CodigoArticuloDTO> Codigos { get; init; }
}

/// <summary>Un código del artículo. EsInterno = lo generó la empresa; si no, es el de fábrica.</summary>
public sealed record CodigoArticuloDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required bool EsInterno { get; init; }
    public required bool Activo { get; init; }
}
