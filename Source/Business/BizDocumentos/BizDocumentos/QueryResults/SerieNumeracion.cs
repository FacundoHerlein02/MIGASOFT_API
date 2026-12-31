namespace BizDocumentos.QueryResults;

/// <summary>Identidad de una serie: qué contador le toca a un documento. Se arma con <see cref="Interna"/> o <see cref="Fiscal"/>.</summary>
public sealed record SerieNumeracion
{
    public required short ObjetoId { get; init; }

    public required int TipoComprobanteId { get; init; }

    /// <summary>Null en una serie fiscal: la comparten todas las sucursales que usan el punto de venta.</summary>
    public int? SucursalId { get; private init; }

    /// <summary>0 si no corta por año. Una serie fiscal nunca corta.</summary>
    public short Anio { get; private init; }

    public string? Prefijo { get; private init; }

    public short? PuntoVenta { get; private init; }

    private SerieNumeracion()
    {
    }

    /// <summary>Lo que va delante del número: el prefijo de la sucursal o el punto de venta en 4 dígitos.</summary>
    public string Encabezado => PuntoVenta is { } puntoVenta ? puntoVenta.ToString("0000") : Prefijo!;

    /// <summary>Un contador por objeto, tipo, sucursal y año.</summary>
    public static SerieNumeracion Interna(short objetoId, int tipoComprobanteId, int sucursalId, short anio, string prefijo) => new()
    {
        ObjetoId = objetoId,
        TipoComprobanteId = tipoComprobanteId,
        SucursalId = sucursalId,
        Anio = anio,
        Prefijo = prefijo
    };

    /// <summary>Un contador por punto de venta y tipo, como lo exige ARCA.</summary>
    public static SerieNumeracion Fiscal(short objetoId, int tipoComprobanteId, short puntoVenta) => new()
    {
        ObjetoId = objetoId,
        TipoComprobanteId = tipoComprobanteId,
        PuntoVenta = puntoVenta
    };
}

/// <summary>El número que se tomó de una serie, y la serie de la que salió.</summary>
public sealed record NumeroTomado(int SecuenciaNumericaId, long Numero);

/// <summary>El punto de venta con el que factura una sucursal. Habilitado = activo y sin baja.</summary>
public sealed record PuntoVentaSucursal(short Numero, bool Habilitado);

/// <summary>El último documento grabado en una serie fiscal.</summary>
public sealed record UltimoEmitido(long Numero, DateOnly Fecha);

/// <summary>El documento recién emitido: su Id y su identidad visible (encabezado-número).</summary>
public sealed record DocumentoEmitido(int Id, string Encabezado, long Numero);
