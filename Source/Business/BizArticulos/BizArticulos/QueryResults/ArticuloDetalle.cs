using BizArticulos.Entities;

namespace BizArticulos.QueryResults;

/// <summary>El artículo con sus códigos vigentes, tal como lo edita la pantalla. Su RowVersion protege a todo el agregado.</summary>
public sealed record ArticuloDetalle(Articulo Articulo, IReadOnlyList<ArticuloCodigo> Codigos);
