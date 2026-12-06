namespace ApiWeb.Contracts.Articulos;

/// <summary>Un código del artículo (barras, QR o interno).</summary>
public sealed record CodigoArticuloRequest
{
    /// <summary>null = código nuevo. En la modificación identifica el código existente; en el alta se ignora.</summary>
    public int? Id { get; init; }

    public string Codigo { get; init; } = string.Empty;

    /// <summary>true = lo generó la empresa; false = es el código de fábrica del producto.</summary>
    public bool EsInterno { get; init; }

    /// <summary>true por defecto: si la UI no lo manda, no desactiva el código por accidente.</summary>
    public bool Activo { get; init; } = true;
}
