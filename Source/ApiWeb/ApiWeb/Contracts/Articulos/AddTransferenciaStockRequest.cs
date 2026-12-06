namespace ApiWeb.Contracts.Articulos;

/// <summary>Transferencia de mercadería entre sucursales. Los números de los dos documentos y la fecha (hoy) los pone la API.</summary>
public sealed record AddTransferenciaStockRequest
{
    /// <summary>Usuario que carga la transferencia. La API no tiene autenticación: lo informa la UI.</summary>
    public int UserId { get; init; }

    /// <summary>Sucursal de la que sale la mercadería: tiene que tener stock suficiente.</summary>
    public int SucursalOrigenId { get; init; }

    /// <summary>Sucursal a la que entra la mercadería. Distinta del origen.</summary>
    public int SucursalDestinoId { get; init; }

    public string? Observaciones { get; init; }

    /// <summary>Una línea por artículo.</summary>
    public IReadOnlyList<LineaStockRequest> Lineas { get; init; } = [];
}
