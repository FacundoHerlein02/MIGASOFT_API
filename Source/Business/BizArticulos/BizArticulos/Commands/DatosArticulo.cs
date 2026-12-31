using BizArticulos.Entities;

namespace BizArticulos.Commands;

/// <summary>
/// Datos del artículo comunes al alta y la modificación: la ficha y su lista final de códigos.
/// TratamientoIVA null = no se indicó: gravado en el alta, el que ya tenía en la modificación.
/// </summary>
public sealed record DatosArticulo(
    string Codigo,
    string Descripcion,
    string ArticuloTipoId,
    int UnidadMedidaId,
    bool ControlaStock,
    int AlicuotaIVAId,
    bool Activo,
    IReadOnlyList<DatosCodigoArticulo> Codigos,
    string? TratamientoIVA = null)
{
    /// <summary>La ficha como entidad. Id y RowVersion solo vienen en la modificación.</summary>
    public Articulo ToArticulo(string tratamientoIva, int id = 0, byte[]? rowVersion = null) => new()
    {
        Id = id,
        Codigo = Codigo,
        Descripcion = Descripcion,
        ArticuloTipoId = ArticuloTipoId,
        UnidadMedidaId = UnidadMedidaId,
        ControlaStock = ControlaStock,
        AlicuotaIVAId = AlicuotaIVAId,
        TratamientoIVA = tratamientoIva,
        Activo = Activo,
        RowVersion = rowVersion ?? []
    };

    public IReadOnlyList<ArticuloCodigo> ToCodigos() =>
        [.. Codigos.Select(c => new ArticuloCodigo { Id = c.Id, Codigo = c.Codigo, EsInterno = c.EsInterno, Activo = c.Activo })];
}

/// <summary>Un código del artículo. Id 0 = código nuevo.</summary>
public sealed record DatosCodigoArticulo(int Id, string Codigo, bool EsInterno, bool Activo);
