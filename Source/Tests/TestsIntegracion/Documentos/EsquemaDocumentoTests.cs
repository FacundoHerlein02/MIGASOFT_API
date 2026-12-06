using Microsoft.Data.SqlClient;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Documentos;

/// <summary>
/// Reglas que garantiza el esquema de documentos (DataBase/Tablas): identidad única del documento, comprobante como
/// hijo de su documento, prefijo de sucursal que no se reutiliza y semillas de los tipos de stock.
/// </summary>
public class EsquemaDocumentoTests(ApiFixture api) : PruebaIntegracion(api)
{
    [Fact]
    public async Task Tipo_prefijo_y_numero_repetidos_se_rechazan_aunque_la_serie_sea_otra()
    {
        // Dos series del mismo tipo y prefijo (años distintos) son válidas; un mismo número en las dos, no.
        await Api.EjecutarSqlAsync($"""
            INSERT SecuenciaNumerica(ObjetoId, TipoComprobanteId, SucursalId, Anio, Prefijo, CreateUserId)
            VALUES ({ObjetoStockSql}, {TipoSql("AJE")}, {Catalogos.SucursalId}, 2026, '0001', {Usuario}),
                   ({ObjetoStockSql}, {TipoSql("AJE")}, {Catalogos.SucursalId}, 2027, '0001', {Usuario});
            INSERT Documento(TipoComprobanteId, SecuenciaNumericaId, SucursalId, Prefijo, Numero, Fecha, CreateUserId)
            SELECT TOP 1 TipoComprobanteId, Id, SucursalId, Prefijo, 1, '2026-12-01', {Usuario}
            FROM SecuenciaNumerica WHERE Anio = 2026;
            """, Ct);

        var error = await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync($"""
            INSERT Documento(TipoComprobanteId, SecuenciaNumericaId, SucursalId, Prefijo, Numero, Fecha, CreateUserId)
            SELECT TOP 1 TipoComprobanteId, Id, SucursalId, Prefijo, 1, '2027-01-02', {Usuario}
            FROM SecuenciaNumerica WHERE Anio = 2027;
            """, Ct));

        error.Message.ShouldContain("UX_Documento_Tipo_Serie_Numero");
    }

    [Fact]
    public async Task Un_comprobante_sin_su_documento_se_rechaza()
    {
        var error = await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync($"""
            INSERT Comprobante(Id, ClienteId, MonedaId, CondicionVentaId)
            VALUES ({Inexistente}, {Inexistente}, {Catalogos.PesosId}, (SELECT TOP 1 Id FROM CondicionVenta ORDER BY Id));
            """, Ct));

        error.Message.ShouldContain("FK_Comprobante_Documento");
    }

    [Fact]
    public async Task El_prefijo_de_una_sucursal_dada_de_baja_no_se_puede_reutilizar()
    {
        await Api.EjecutarSqlAsync($"""
            INSERT Sucursal(Codigo, Descripcion, Prefijo, CreateUserId, IsDeleted) VALUES ('S9', 'Sucursal cerrada', '0009', {Usuario}, 1);
            """, Ct);

        var error = await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync($"""
            INSERT Sucursal(Codigo, Descripcion, Prefijo, CreateUserId) VALUES ('S10', 'Sucursal nueva', '0009', {Usuario});
            """, Ct));

        error.Message.ShouldContain("UX_Sucursal_Prefijo");
    }

    [Fact]
    public async Task Las_semillas_traen_los_tipos_de_stock_con_su_impacto_y_su_grupo()
    {
        var tipos = await Api.EscalarAsync<string>("""
            SELECT STRING_AGG(CONCAT(t.Codigo, ':', t.ImpactoStock, ':', g.Codigo), ',') WITHIN GROUP (ORDER BY t.Codigo)
            FROM TipoComprobante t JOIN TipoComprobanteGrupo g ON g.Id = t.TipoComprobanteGrupoId
            WHERE t.Codigo IN ('AJI', 'AJE', 'MER', 'TRS', 'TRE')
              AND t.CodigoARCA IS NULL AND t.Letra IS NULL AND t.Signo IS NULL;
            """, Ct);

        tipos.ShouldBe(
            "AJE:R:AJUSTES_STOCK,AJI:S:AJUSTES_STOCK,MER:R:AJUSTES_STOCK,TRE:S:TRANSFERENCIAS_STOCK,TRS:R:TRANSFERENCIAS_STOCK");
    }

    [Fact]
    public async Task La_numeracion_de_stock_no_corta_por_anio()
    {
        var objeto = await Api.EscalarAsync<string>(
            "SELECT CONCAT(CAST(CortaPorAnio AS int), ':', CAST(RequierePuntoVenta AS int)) FROM SecuenciaObjeto WHERE Codigo = 'MOVIMIENTO_STOCK'",
            Ct);

        objeto.ShouldBe("0:0");
    }

    private const string ObjetoStockSql = "(SELECT Id FROM SecuenciaObjeto WHERE Codigo = 'MOVIMIENTO_STOCK')";

    private static string TipoSql(string codigo) => $"(SELECT Id FROM TipoComprobante WHERE Codigo = '{codigo}')";
}
