using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Articulos;

/// <summary>Atajos de los tests de artículos: bodies del alta y la modificación, y stock o movimientos cargados por SQL.</summary>
public abstract class PruebaArticulo(ApiFixture api) : PruebaIntegracion(api)
{
    protected const string Ruta = "MIGASOFT/articulos";

    protected int KilogramoId { get; private set; }

    protected int UnidadId { get; private set; }

    protected int AlicuotaGeneralId { get; private set; }

    protected int AjusteIngresoId { get; private set; }

    protected int AjusteEgresoId { get; private set; }

    protected int MermaId { get; private set; }

    protected int TransferenciaSalidaId { get; private set; }

    protected int TransferenciaEntradaId { get; private set; }

    // Unidades, alícuotas y tipos de comprobante son semillas de los scripts: sus Id dependen del orden de inserción.
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        KilogramoId = await Api.EscalarAsync<int>("SELECT Id FROM UnidadMedida WHERE Simbolo = 'KG'", Ct);
        UnidadId = await Api.EscalarAsync<int>("SELECT Id FROM UnidadMedida WHERE Simbolo = 'UN'", Ct);
        AlicuotaGeneralId = await Api.EscalarAsync<int>("SELECT Id FROM AlicuotaIVA WHERE CodigoArca = 5", Ct);
        AjusteIngresoId = await TipoComprobanteIdAsync("AJI");
        AjusteEgresoId = await TipoComprobanteIdAsync("AJE");
        MermaId = await TipoComprobanteIdAsync("MER");
        TransferenciaSalidaId = await TipoComprobanteIdAsync("TRS");
        TransferenciaEntradaId = await TipoComprobanteIdAsync("TRE");
    }

    private Task<int> TipoComprobanteIdAsync(string codigo) =>
        Api.EscalarAsync<int>($"SELECT Id FROM TipoComprobante WHERE Codigo = '{codigo}'", Ct);

    protected static object Linea(int articuloId, decimal cantidad) => new { articuloId, cantidad };

    /// <summary>POST de un ajuste de stock. Por defecto, en la sucursal de los catálogos de prueba.</summary>
    protected Task<RespuestaApi> AjusteAsync(int tipoComprobanteId, object[] lineas, int? sucursalId = null, string? observaciones = null) =>
        Api.PostAsync("MIGASOFT/movimientos-stock", new
        {
            userId = Usuario,
            tipoComprobanteId,
            sucursalId = sucursalId ?? Catalogos.SucursalId,
            observaciones,
            lineas
        }, Ct);

    /// <summary>POST de una transferencia. Por defecto sale de la sucursal de los catálogos de prueba.</summary>
    protected Task<RespuestaApi> TransferenciaAsync(int sucursalDestinoId, object[] lineas, int? sucursalOrigenId = null,
        string? observaciones = null) =>
        Api.PostAsync("MIGASOFT/transferencias-stock", new
        {
            userId = Usuario,
            sucursalOrigenId = sucursalOrigenId ?? Catalogos.SucursalId,
            sucursalDestinoId,
            observaciones,
            lineas
        }, Ct);

    /// <summary>Otra sucursal además de la de los catálogos, con su propio prefijo. Devuelve su Id.</summary>
    protected Task<int> CrearSucursalAsync(string codigo = "S2", string prefijo = "0002") =>
        Api.EscalarAsync<int>($"""
            INSERT Sucursal(Codigo, Descripcion, Prefijo, CreateUserId) VALUES ('{codigo}', 'Sucursal {codigo}', '{prefijo}', 1);
            SELECT CAST(SCOPE_IDENTITY() AS int);
            """, Ct);

    /// <summary>Alta de un artículo que controla stock. Devuelve solo su Id.</summary>
    protected async Task<int> CrearArticuloAsync(string codigo, string descripcion = "Pan francés") =>
        (await AltaAsync(Alta(codigo, descripcion: descripcion))).Debe(HttpStatusCode.Created).Id;

    /// <summary>Stock guardado del artículo en la sucursal. Falla si todavía no tiene fila.</summary>
    protected Task<decimal> StockAsync(int articuloId, int? sucursalId = null) =>
        Api.EscalarAsync<decimal>(
            $"SELECT Stock FROM ArticuloStock WHERE ArticuloId = {articuloId} AND SucursalId = {sucursalId ?? Catalogos.SucursalId}", Ct);

    protected object Alta(string codigo, object[]? codigos = null, string tipo = "P", int? unidadMedidaId = null,
        bool controlaStock = true, int? alicuotaIvaId = null, string descripcion = "Pan francés", int userId = Usuario) => new
    {
        userId,
        codigo,
        descripcion,
        articuloTipoId = tipo,
        unidadMedidaId = unidadMedidaId ?? KilogramoId,
        controlaStock,
        alicuotaIVAId = alicuotaIvaId ?? AlicuotaGeneralId,
        codigos = codigos ?? []
    };

    protected static object CodigoBarras(string codigo, int? id = null, bool esInterno = false) =>
        new { id, codigo, esInterno, activo = true };

    protected Task<RespuestaApi> AltaAsync(object cuerpo) => Api.PostAsync(Ruta, cuerpo, Ct);

    /// <summary>Alta por la API de un producto en kilos que controla stock. Devuelve el detalle guardado.</summary>
    protected async Task<JsonElement> CrearAsync(string codigo, params object[] codigos) =>
        (await AltaAsync(Alta(codigo, codigos))).Debe(HttpStatusCode.Created).Data;

    protected async Task<JsonElement> DetalleAsync(int articuloId) =>
        (await Api.GetAsync($"{Ruta}/{articuloId}", Ct)).Debe(HttpStatusCode.OK).Data;

    /// <summary>PUT con el estado final del artículo. Por defecto repite los datos actuales; se cambia solo lo que se pase.</summary>
    protected Task<RespuestaApi> ModificarAsync(JsonElement detalle, object[] codigos, string? descripcion = null,
        int? unidadMedidaId = null, bool? controlaStock = null, string? rowVersion = null) =>
        Api.PutAsync($"{Ruta}/{detalle.GetProperty("id").GetInt32()}", new
        {
            userId = 2,
            rowVersion = rowVersion ?? detalle.GetProperty("rowVersion").GetString(),
            codigo = detalle.GetProperty("codigo").GetString(),
            descripcion = descripcion ?? detalle.GetProperty("descripcion").GetString(),
            articuloTipoId = detalle.GetProperty("articuloTipoId").GetString(),
            unidadMedidaId = unidadMedidaId ?? detalle.GetProperty("unidadMedidaId").GetInt32(),
            controlaStock = controlaStock ?? detalle.GetProperty("controlaStock").GetBoolean(),
            alicuotaIVAId = detalle.GetProperty("alicuotaIVAId").GetInt32(),
            activo = true,
            codigos
        }, Ct);

    /// <summary>Los códigos actuales tal cual, para un PUT que no los cambia.</summary>
    protected static object[] CodigosActuales(JsonElement detalle) =>
        [.. detalle.GetProperty("codigos").EnumerateArray().Select(c => CodigoBarras(
            c.GetProperty("codigo").GetString()!, c.GetProperty("id").GetInt32(), c.GetProperty("esInterno").GetBoolean()))];

    protected static int IdDelCodigo(JsonElement detalle, string codigo) =>
        detalle.GetProperty("codigos").EnumerateArray()
            .Single(c => c.GetProperty("codigo").GetString() == codigo).GetProperty("id").GetInt32();

    protected Task<RespuestaApi> BorrarAsync(int articuloId, string? rowVersion, int userId = 3) =>
        Api.DeleteAsync(rowVersion is null
            ? $"{Ruta}/{articuloId}?userId={userId}"
            : $"{Ruta}/{articuloId}?userId={userId}&rowVersion={Uri.EscapeDataString(rowVersion)}", Ct);

    // Todavía no hay registro de movimientos (Fase 3): el stock y el kardex se cargan por SQL.
    protected Task CargarStockAsync(int articuloId, decimal stock, int? sucursalId = null) =>
        Api.EjecutarSqlAsync($"""
            INSERT ArticuloStock(SucursalId, ArticuloId, Stock, CreateUserId)
            VALUES ({sucursalId ?? Catalogos.SucursalId}, {articuloId}, {stock.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {Usuario});
            """, Ct);

    protected async Task CargarMovimientoAsync(int articuloId)
    {
        var documentoId = await CrearDocumentoDeStockAsync();
        await Api.EjecutarSqlAsync($"""
            INSERT ArticuloKardex(DocumentoId, DocumentoLinea, ArticuloId, SucursalId, Impacto, FechaMovimiento, Cantidad, CreateUserId)
            VALUES ({documentoId}, 1, {articuloId}, {Catalogos.SucursalId}, 'R', '2026-12-01', 1, {Usuario});
            """, Ct);
    }

    /// <summary>Un ajuste de egreso con su serie interna, como lo va a emitir la numeración automática.</summary>
    protected Task<int> CrearDocumentoDeStockAsync() =>
        Api.EscalarAsync<int>($"""
            DECLARE @tipo int = (SELECT Id FROM TipoComprobante WHERE Codigo = 'AJE'), @serie int;
            INSERT SecuenciaNumerica(ObjetoId, TipoComprobanteId, SucursalId, Prefijo, CreateUserId)
            VALUES ((SELECT Id FROM SecuenciaObjeto WHERE Codigo = 'MOVIMIENTO_STOCK'), @tipo, {Catalogos.SucursalId}, '0001', {Usuario});
            SET @serie = SCOPE_IDENTITY();
            INSERT Documento(TipoComprobanteId, SecuenciaNumericaId, SucursalId, Prefijo, Numero, Fecha, CreateUserId)
            VALUES (@tipo, @serie, {Catalogos.SucursalId}, '0001', 1, '2026-12-01', {Usuario});
            SELECT CAST(SCOPE_IDENTITY() AS int);
            """, Ct);
}
