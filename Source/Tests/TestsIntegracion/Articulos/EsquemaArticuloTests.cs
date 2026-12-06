using Microsoft.Data.SqlClient;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Articulos;

/// <summary>
/// Reglas que garantiza el esquema de artículos y stock (DataBase/Tablas): stock nunca negativo, kardex con cantidad
/// positiva y semillas de los catálogos (tipos de artículo, unidades de medida, alícuotas de IVA con su código de ARCA).
/// </summary>
public class EsquemaArticuloTests(ApiFixture api) : PruebaArticulo(api)
{
    [Fact]
    public async Task El_stock_negativo_se_rechaza()
    {
        var articuloId = await CrearArticuloAsync();

        var error = await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync($"""
            INSERT ArticuloStock(SucursalId, ArticuloId, Stock, CreateUserId) VALUES ({Catalogos.SucursalId}, {articuloId}, -0.5, {Usuario});
            """, Ct));

        error.Message.ShouldContain("CK_ArticuloStock_Stock");
    }

    [Fact]
    public async Task Un_articulo_tiene_una_sola_fila_de_stock_por_sucursal()
    {
        var articuloId = await CrearArticuloAsync();
        await Api.EjecutarSqlAsync($"""
            INSERT ArticuloStock(SucursalId, ArticuloId, Stock, CreateUserId) VALUES ({Catalogos.SucursalId}, {articuloId}, 12.5, {Usuario});
            """, Ct);

        var error = await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync($"""
            INSERT ArticuloStock(SucursalId, ArticuloId, Stock, CreateUserId) VALUES ({Catalogos.SucursalId}, {articuloId}, 1, {Usuario});
            """, Ct));

        error.Message.ShouldContain("UQ_ArticuloStock_Sucursal_Articulo");
    }

    [Fact]
    public async Task El_kardex_rechaza_cantidad_cero()
    {
        var articuloId = await CrearArticuloAsync();
        var documentoId = await CrearDocumentoDeStockAsync();

        var error = await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync($"""
            INSERT ArticuloKardex(DocumentoId, DocumentoLinea, ArticuloId, SucursalId, Impacto, FechaMovimiento, Cantidad, CreateUserId)
            VALUES ({documentoId}, 1, {articuloId}, {Catalogos.SucursalId}, 'R', '2026-12-01', 0, {Usuario});
            """, Ct));

        error.Message.ShouldContain("CK_ArticuloKardex_Cantidad");
    }

    [Fact]
    public async Task El_kardex_guarda_cantidades_fraccionarias_en_la_unidad_base()
    {
        var articuloId = await CrearArticuloAsync();
        var documentoId = await CrearDocumentoDeStockAsync();

        await Api.EjecutarSqlAsync($"""
            INSERT ArticuloKardex(DocumentoId, DocumentoLinea, ArticuloId, SucursalId, Impacto, FechaMovimiento, Cantidad, CreateUserId)
            VALUES ({documentoId}, 1, {articuloId}, {Catalogos.SucursalId}, 'R', '2026-12-01', 0.3505, {Usuario});
            """, Ct);

        (await Api.EscalarAsync<decimal>($"SELECT Cantidad FROM ArticuloKardex WHERE DocumentoId = {documentoId}", Ct)).ShouldBe(0.3505m);
    }

    [Fact]
    public async Task Las_semillas_traen_los_tipos_de_articulo_las_unidades_y_las_alicuotas_de_ARCA()
    {
        (await Api.EscalarAsync<string>(
            "SELECT STRING_AGG(CONCAT(Id, ':', Descripcion), ',') WITHIN GROUP (ORDER BY Id) FROM ArticuloTipo", Ct))
            .ShouldBe("I:Insumo,M:Materia prima,P:Producto,S:Servicio");

        (await Api.EscalarAsync<string>(
            "SELECT STRING_AGG(Simbolo, ',') WITHIN GROUP (ORDER BY Simbolo) FROM UnidadMedida", Ct))
            .ShouldBe("G,KG,L,ML,UN");

        (await Api.EscalarAsync<string>(
            "SELECT STRING_AGG(CONCAT(CodigoArca, ':', Alicuota), ',') WITHIN GROUP (ORDER BY CodigoArca) FROM AlicuotaIVA", Ct))
            .ShouldBe("3:0.00,4:10.50,5:21.00,6:27.00");
    }

    // Todavía no hay ABM de artículos: se arma por SQL con los catálogos sembrados.
    private Task<int> CrearArticuloAsync() =>
        Api.EscalarAsync<int>($"""
            INSERT Articulo(Codigo, Descripcion, ArticuloTipoId, UnidadMedidaId, ControlaStock, AlicuotaIVAId, Activo, CreateUserId)
            VALUES ('PAN01', 'Pan frances', 'P', (SELECT Id FROM UnidadMedida WHERE Simbolo = 'KG'), 1,
                    (SELECT Id FROM AlicuotaIVA WHERE CodigoArca = 4), 1, {Usuario});
            SELECT CAST(SCOPE_IDENTITY() AS int);
            """, Ct);
}
