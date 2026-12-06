namespace ApiWeb.Contracts.Articulos;

/// <summary>
/// JSON del PUT: el estado FINAL del artículo, con la misma forma que <see cref="ArticuloDetalleDTO"/>.
/// Códigos: con Id = modificar, sin Id = nuevo, el que no viene = se da de baja.
/// </summary>
public sealed record UpdateArticuloRequest : IDatosArticuloRequest
{
    /// <summary>Usuario que modifica. La API no tiene autenticación: lo informa la UI.</summary>
    public int UserId { get; init; }

    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    public string Codigo { get; init; } = string.Empty;

    public string Descripcion { get; init; } = string.Empty;

    public string ArticuloTipoId { get; init; } = string.Empty;

    public int UnidadMedidaId { get; init; }

    public bool ControlaStock { get; init; }

    public int AlicuotaIVAId { get; init; }

    /// <summary>true por defecto: si la UI no lo manda, no desactiva el artículo por accidente.</summary>
    public bool Activo { get; init; } = true;

    public IReadOnlyList<CodigoArticuloRequest> Codigos { get; init; } = [];
}
