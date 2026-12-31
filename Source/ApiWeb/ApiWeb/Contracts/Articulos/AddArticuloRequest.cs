namespace ApiWeb.Contracts.Articulos;

/// <summary>Alta de un artículo con sus códigos.</summary>
public sealed record AddArticuloRequest : IDatosArticuloRequest
{
    public string Codigo { get; init; } = string.Empty;

    public string Descripcion { get; init; } = string.Empty;

    /// <summary>P Producto, M Materia prima, I Insumo, S Servicio (ver GET MIGASOFT/tipos-articulo).</summary>
    public string ArticuloTipoId { get; init; } = string.Empty;

    /// <summary>Unidad base: el stock y el precio van en esta unidad.</summary>
    public int UnidadMedidaId { get; init; }

    public bool ControlaStock { get; init; }

    public int AlicuotaIVAId { get; init; }

    /// <summary>G gravado, E exento, N no gravado. Exento y no gravado llevan la alícuota de 0 %. Sin él, gravado.</summary>
    public string? TratamientoIVA { get; init; }

    /// <summary>true por defecto: un artículo nuevo se puede usar enseguida.</summary>
    public bool Activo { get; init; } = true;

    public IReadOnlyList<CodigoArticuloRequest> Codigos { get; init; } = [];
}
