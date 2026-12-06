using BizArticulos.Entities;
using BizArticulos.QueryResults;
using BizCore.Results;

namespace BizArticulos.Interfaces;

/// <summary>Lectura y escritura del agregado del artículo (ficha y códigos).</summary>
public interface IArticuloRepository
{
    /// <summary>Guarda el artículo con sus códigos y devuelve su Id. Un código duplicado se informa como 409.</summary>
    Task<Result<int>> AddAsync(int userId, Articulo articulo, IReadOnlyList<ArticuloCodigo> codigos, CancellationToken ct);

    /// <summary>Artículo no borrado con sus códigos no borrados. NotFound si no existe o está borrado.</summary>
    Task<Result<ArticuloDetalle>> GetDetalleAsync(int articuloId, CancellationToken ct);

    /// <summary>true si el artículo existe y no está borrado.</summary>
    Task<bool> ExisteAsync(int articuloId, CancellationToken ct);

    /// <summary>
    /// Artículos no borrados (activos o no) cuyo código o descripción contiene el texto, o con un código de barras
    /// igual al texto. Ordenados por descripción, hasta el límite.
    /// </summary>
    Task<IReadOnlyList<ArticuloResumen>> BrowseAsync(string texto, int limite, CancellationToken ct);

    /// <summary>
    /// Sincroniza el artículo y sus códigos con el estado final, chequeando el RowVersion del artículo
    /// (si otro usuario lo modificó, GEN_REGISTRO_MODIFICADO). Debe correr dentro de una transacción.
    /// </summary>
    Task<Result> UpdateAsync(int userId, Articulo articulo, IReadOnlyList<ArticuloCodigo> codigos, CancellationToken ct);

    /// <summary>Baja lógica del artículo y sus códigos, chequeando el RowVersion. Debe correr dentro de una transacción.</summary>
    Task<Result> SoftDeleteAsync(int userId, int articuloId, byte[] rowVersion, CancellationToken ct);
}
