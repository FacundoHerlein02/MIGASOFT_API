namespace ApiWeb.Contracts.Articulos;

/// <summary>Ajuste manual de stock (ingreso, egreso o merma). El número y la fecha (hoy) los pone la API.</summary>
public sealed record AddAjusteStockRequest
{
    /// <summary>Usuario que carga el ajuste. La API no tiene autenticación: lo informa la UI.</summary>
    public int UserId { get; init; }

    /// <summary>Un tipo de GET MIGASOFT/movimientos-stock/tipos-ajuste.</summary>
    public int TipoComprobanteId { get; init; }

    public int SucursalId { get; init; }

    public string? Observaciones { get; init; }

    /// <summary>Una línea por artículo.</summary>
    public IReadOnlyList<LineaStockRequest> Lineas { get; init; } = [];
}

/// <summary>Cantidad en la unidad base del artículo, siempre positiva: si suma o resta lo dice el tipo.</summary>
public sealed record LineaStockRequest
{
    public int ArticuloId { get; init; }
    public decimal Cantidad { get; init; }
}
