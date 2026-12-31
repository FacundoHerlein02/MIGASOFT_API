using Microsoft.Data.SqlClient;
using TestsIntegracion.Articulos;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Facturacion;

/// <summary>
/// Reglas que garantiza el esquema de facturación (DataBase/Tablas): renglones de concepto y de devolución, punto de
/// venta compartido entre sucursales, códigos de autorización de un solo uso, condiciones de venta y planes, y semillas
/// de los comprobantes fiscales.
/// </summary>
public class EsquemaFacturacionTests(ApiFixture api) : PruebaArticulo(api)
{
    [Fact]
    public async Task Un_renglon_de_devolucion_queda_unido_al_renglon_de_la_factura()
    {
        var (facturaId, articuloId) = await CrearFacturaAsync();
        await AgregarRenglonAsync(facturaId, orden: 1, articuloId, precio: 1000);
        await AgregarRenglonAsync(facturaId, orden: 2, articuloId, precio: 800);
        var notaId = await CrearComprobanteAsync("NCB", numero: 1, facturaId);

        await AgregarRenglonAsync(notaId, orden: 1, articuloId, precio: 800, origenSql: RenglonSql(facturaId, 2));

        var devuelto = await Api.EscalarAsync<string>($"""
            SELECT CONCAT(f.ComprobanteId, ':', f.Orden, ':', CAST(f.PrecioUnitario AS int))
            FROM ComprobanteDetalle n JOIN ComprobanteDetalle f ON f.Id = n.DetalleOrigenId
            WHERE n.ComprobanteId = {notaId};
            """, Ct);
        devuelto.ShouldBe($"{facturaId}:2:800");
    }

    [Fact]
    public async Task Un_renglon_no_puede_devolver_uno_que_no_existe()
    {
        var (facturaId, articuloId) = await CrearFacturaAsync();

        var error = await Should.ThrowAsync<SqlException>(() =>
            AgregarRenglonAsync(facturaId, orden: 1, articuloId, precio: 800, origenSql: $"{Inexistente}"));

        error.Message.ShouldContain("FK_ComprobanteDetalle_DetalleOrigen");
    }

    [Fact]
    public async Task Un_renglon_de_concepto_no_lleva_articulo_ni_unidad()
    {
        var (facturaId, _) = await CrearFacturaAsync();

        await AgregarRenglonAsync(facturaId, orden: 1, articuloId: null, precio: 500);

        var renglones = await Api.EscalarAsync<int>(
            $"SELECT COUNT(*) FROM ComprobanteDetalle WHERE ComprobanteId = {facturaId} AND ArticuloId IS NULL AND UnidadSimbolo IS NULL", Ct);
        renglones.ShouldBe(1);
    }

    [Fact]
    public async Task Un_renglon_de_concepto_no_puede_devolver_mercaderia()
    {
        var (facturaId, articuloId) = await CrearFacturaAsync();
        await AgregarRenglonAsync(facturaId, orden: 1, articuloId, precio: 1000);

        var error = await Should.ThrowAsync<SqlException>(() =>
            AgregarRenglonAsync(facturaId, orden: 2, articuloId: null, precio: 1000, origenSql: RenglonSql(facturaId, 1)));

        error.Message.ShouldContain("CK_ComprobanteDetalle_DetalleOrigen");
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(false, "'UN'")]
    public async Task El_articulo_y_su_unidad_van_siempre_juntos(bool conArticulo, string? unidadSql)
    {
        var (facturaId, articuloId) = await CrearFacturaAsync();

        var error = await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync($"""
            INSERT ComprobanteDetalle(ComprobanteId, Orden, ArticuloId, UnidadSimbolo, Descripcion, Cantidad, PrecioUnitario, AlicuotaIVAId, AlicuotaIVA, CreateUserId)
            SELECT TOP 1 {facturaId}, 1, {(conArticulo ? articuloId : "NULL")}, {unidadSql ?? "NULL"}, 'Prueba', 1, 100, Id, 21, {Usuario} FROM AlicuotaIVA;
            """, Ct));

        error.Message.ShouldContain("CK_ComprobanteDetalle_ArticuloUnidad");
    }

    [Fact]
    public async Task Un_comprobante_puede_no_tener_condicion_de_venta()
    {
        var (facturaId, _) = await CrearFacturaAsync();

        await Api.EjecutarSqlAsync($"UPDATE Comprobante SET CondicionVentaId = NULL WHERE Id = {facturaId}", Ct);

        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Comprobante WHERE Id = {facturaId} AND CondicionVentaId IS NULL", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Dos_sucursales_pueden_usar_el_mismo_punto_de_venta()
    {
        await CrearPuntoVentaAsync(7);

        await Api.EjecutarSqlAsync($"""
            INSERT Sucursal(Codigo, Descripcion, Prefijo, PuntoVentaId, CreateUserId)
            SELECT v.Codigo, v.Codigo, v.Codigo, p.Id, {Usuario}
            FROM PuntoVenta p CROSS JOIN (VALUES ('PV-A'), ('PV-B')) AS v (Codigo) WHERE p.Numero = 7;
            """, Ct);

        (await Api.EscalarAsync<int>(
            "SELECT COUNT(*) FROM Sucursal s JOIN PuntoVenta p ON p.Id = s.PuntoVentaId WHERE p.Numero = 7", Ct)).ShouldBe(2);
    }

    [Fact]
    public async Task El_numero_de_un_punto_de_venta_dado_de_baja_no_se_reutiliza()
    {
        await CrearPuntoVentaAsync(7);
        await Api.EjecutarSqlAsync("UPDATE PuntoVenta SET IsDeleted = 1 WHERE Numero = 7", Ct);

        var error = await Should.ThrowAsync<SqlException>(() => CrearPuntoVentaAsync(7));

        error.Message.ShouldContain("UX_PuntoVenta_Numero");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10000)]
    public async Task El_numero_de_punto_de_venta_tiene_que_estar_en_rango(int numero)
    {
        var error = await Should.ThrowAsync<SqlException>(() => CrearPuntoVentaAsync(numero));

        error.Message.ShouldContain("CK_PuntoVenta_Numero");
    }

    [Theory]
    [InlineData("LIMITE_CREDITO", "NULL", "10")]
    [InlineData("DESCUENTO", "1000", "NULL")]
    [InlineData("LIMITE_CREDITO", "NULL", "NULL")]
    [InlineData("DESCUENTO", "NULL", "NULL")]
    public async Task Una_autorizacion_lleva_el_tope_de_su_motivo(string motivo, string importeSql, string porcentajeSql)
    {
        var clienteId = await CrearClienteAsync("AUT1", "2310101010");

        var error = await Should.ThrowAsync<SqlException>(() => AutorizarAsync(clienteId, motivo, importeSql, porcentajeSql));

        error.Message.ShouldContain("CK_AutorizacionVenta_Tope");
    }

    [Fact]
    public async Task Una_autorizacion_usada_dice_en_que_comprobante_quien_y_cuando()
    {
        var (facturaId, _) = await CrearFacturaAsync();
        await AutorizarAsync(await ClienteDeAsync(facturaId), "DESCUENTO", "NULL", "10");

        var error = await Should.ThrowAsync<SqlException>(() =>
            Api.EjecutarSqlAsync($"UPDATE AutorizacionVenta SET ComprobanteId = {facturaId}", Ct));
        error.Message.ShouldContain("CK_AutorizacionVenta_Uso");

        await Api.EjecutarSqlAsync(
            $"UPDATE AutorizacionVenta SET ComprobanteId = {facturaId}, UsadoUserId = {Usuario}, UsadoDateUtc = SYSUTCDATETIME()", Ct);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM AutorizacionVenta WHERE ComprobanteId = {facturaId}", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Las_semillas_traen_los_comprobantes_fiscales_con_su_codigo_de_ARCA()
    {
        var tipos = await Api.EscalarAsync<string>("""
            SELECT STRING_AGG(CONCAT(Codigo, ':', CodigoARCA, ':', Letra, ':', Signo, ':', ImpactoStock), ',') WITHIN GROUP (ORDER BY CodigoARCA)
            FROM TipoComprobante WHERE CodigoARCA IS NOT NULL;
            """, Ct);

        tipos.ShouldBe("FACTA:1:A:D:R,NDA:2:A:D:,NCA:3:A:C:S,FACTB:6:B:D:R,NDB:7:B:D:,NCB:8:B:C:S,FACTC:11:C:D:R,NDC:12:C:D:,NCC:13:C:C:S");
    }

    [Fact]
    public async Task La_numeracion_de_comprobantes_exige_punto_de_venta_y_no_corta_por_anio()
    {
        var objeto = await Api.EscalarAsync<string>(
            "SELECT CONCAT(CAST(CortaPorAnio AS int), ':', CAST(RequierePuntoVenta AS int)) FROM SecuenciaObjeto WHERE Codigo = 'COMPROBANTE'", Ct);

        objeto.ShouldBe("0:1");
    }

    [Fact]
    public async Task Hay_un_plan_base_de_cuenta_corriente_en_una_cuota_sin_interes()
    {
        var coeficiente = await Api.EscalarAsync<decimal>(
            "SELECT Coeficiente FROM PlanFinanciacion WHERE MarcaTarjetaId IS NULL AND CantidadCuotas = 1 AND IsDeleted = 0", Ct);

        coeficiente.ShouldBe(1m);
    }

    [Fact]
    public async Task Las_tres_condiciones_de_venta_vienen_cargadas_y_sin_descuento()
    {
        var condiciones = await Api.EscalarAsync<string>("""
            SELECT STRING_AGG(CONCAT(Codigo, ':', CAST(RequiereCuentaCorriente AS int), ':', DescuentoPorcentaje, ':', CAST(Activo AS int)), ',') WITHIN GROUP (ORDER BY Id)
            FROM CondicionVenta;
            """, Ct);

        condiciones.ShouldBe("CONTADO:0:0.00:1,CUENTA_CORRIENTE:1:0.00:1,TARJETA:0:0.00:1");
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("100")]
    public async Task El_descuento_de_una_condicion_va_de_cero_a_menos_de_cien(string porcentaje)
    {
        var error = await Should.ThrowAsync<SqlException>(() => InsertarCondicionAsync("PRUEBA", porcentaje));

        error.Message.ShouldContain("CK_CondicionVenta_DescuentoPorcentaje");
    }

    [Fact]
    public async Task El_codigo_de_una_condicion_no_se_repite()
    {
        var error = await Should.ThrowAsync<SqlException>(() => InsertarCondicionAsync("CONTADO", "0"));

        error.Message.ShouldContain("UX_CondicionVenta_Codigo");
    }

    /// <summary>El vencimiento lo define solo el plan: un segundo lugar que lo diga se contradice con él.</summary>
    [Fact]
    public async Task La_condicion_de_venta_no_define_el_vencimiento() =>
        (await Api.EscalarAsync<int>(
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID('CondicionVenta') AND name LIKE '%Vencimiento%'", Ct)).ShouldBe(0);

    [Theory]
    [InlineData("CondicionVenta")]
    [InlineData("MarcaTarjeta")]
    [InlineData("PlanFinanciacion")]
    public async Task Lo_que_se_edita_desde_una_pantalla_tiene_version(string tabla) =>
        (await Api.EscalarAsync<int>(
            $"SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID('{tabla}') AND name = 'RowVersion' AND TYPE_NAME(system_type_id) = 'timestamp'", Ct)).ShouldBe(1);

    /// <summary>El interés de la cuenta corriente y el de cada tarjeta son independientes, aunque sean las mismas cuotas.</summary>
    [Fact]
    public async Task Las_mismas_cuotas_pueden_tener_un_plan_propio_y_otros_por_tarjeta_con_distinto_interes()
    {
        await Api.EjecutarSqlAsync("BEGIN TRANSACTION; " + PlanSql("Propio 6", "NULL", "1.60") + PlanSql("Visa 6", MarcaSql("Visa"), "1.25")
            + PlanSql("Visa 6 promo", MarcaSql("Visa"), "1.10") + PlanSql("Naranja 6", MarcaSql("Naranja"), "1.30") + " ROLLBACK;", Ct);

        var error = await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync(
            "SET XACT_ABORT ON; BEGIN TRANSACTION; " + PlanSql("Propio 6", "NULL", "1.60") + PlanSql("Propio 6 bis", "NULL", "1.70") + " ROLLBACK;", Ct));
        error.Message.ShouldContain("UX_PlanFinanciacion_CuentaCorriente");
    }

    private Task InsertarCondicionAsync(string codigo, string porcentaje) => Api.EjecutarSqlAsync($"""
        INSERT CondicionVenta(Codigo, Descripcion, DescuentoPorcentaje, CreateUserId)
        VALUES ('{codigo}', 'Condicion de prueba', {porcentaje}, {Usuario});
        """, Ct);

    private static string MarcaSql(string descripcion) => $"(SELECT Id FROM MarcaTarjeta WHERE Descripcion = '{descripcion}')";

    private static string PlanSql(string descripcion, string marcaSql, string coeficiente) => $"""
        INSERT PlanFinanciacion(Descripcion, MarcaTarjetaId, CantidadCuotas, Coeficiente, CreateUserId)
        VALUES ('{descripcion}', {marcaSql}, 6, {coeficiente}, {Usuario});
        """;

    private async Task<(int FacturaId, int ArticuloId)> CrearFacturaAsync()
    {
        var articuloId = await CrearArticuloAsync("FAC01");
        await CrearClienteAsync("FAC1", "2310101010");
        return (await CrearComprobanteAsync("FACTB", numero: 1, origenId: null), articuloId);
    }

    /// <summary>Documento y comprobante del único cliente del test, en la serie fiscal del punto de venta 1.</summary>
    private Task<int> CrearComprobanteAsync(string tipo, int numero, int? origenId) =>
        Api.EscalarAsync<int>($"""
            DECLARE @tipo int = (SELECT Id FROM TipoComprobante WHERE Codigo = '{tipo}'), @documento int;
            INSERT SecuenciaNumerica(ObjetoId, TipoComprobanteId, PuntoVenta, CreateUserId)
            SELECT Id, @tipo, 1, {Usuario} FROM SecuenciaObjeto WHERE Codigo = 'COMPROBANTE';
            INSERT Documento(TipoComprobanteId, SecuenciaNumericaId, SucursalId, PuntoVenta, Numero, Fecha, DocumentoOrigenId, CreateUserId)
            VALUES (@tipo, SCOPE_IDENTITY(), {Catalogos.SucursalId}, 1, {numero}, '2026-12-01', {origenId?.ToString() ?? "NULL"}, {Usuario});
            SET @documento = SCOPE_IDENTITY();
            INSERT Comprobante(Id, ClienteId, MonedaId, CondicionVentaId)
            SELECT @documento, Id, {Catalogos.PesosId}, (SELECT TOP 1 Id FROM CondicionVenta ORDER BY Id) FROM Cliente;
            SELECT @documento;
            """, Ct);

    private Task AgregarRenglonAsync(int comprobanteId, int orden, int? articuloId, int precio, string origenSql = "NULL") =>
        Api.EjecutarSqlAsync($"""
            INSERT ComprobanteDetalle(ComprobanteId, Orden, ArticuloId, UnidadSimbolo, DetalleOrigenId, Descripcion, Cantidad, PrecioUnitario, AlicuotaIVAId, AlicuotaIVA, CreateUserId)
            SELECT TOP 1 {comprobanteId}, {orden}, {articuloId?.ToString() ?? "NULL"}, {(articuloId is null ? "NULL" : "'UN'")}, {origenSql}, 'Prueba', 1, {precio}, Id, 21, {Usuario} FROM AlicuotaIVA;
            """, Ct);

    private static string RenglonSql(int comprobanteId, int orden) =>
        $"(SELECT Id FROM ComprobanteDetalle WHERE ComprobanteId = {comprobanteId} AND Orden = {orden})";

    private Task CrearPuntoVentaAsync(int numero) => Api.EjecutarSqlAsync(
        $"INSERT PuntoVenta(Numero, Descripcion, CreateUserId) VALUES ({numero}, 'Punto de venta de prueba', {Usuario})", Ct);

    private Task<int> ClienteDeAsync(int comprobanteId) =>
        Api.EscalarAsync<int>($"SELECT ClienteId FROM Comprobante WHERE Id = {comprobanteId}", Ct);

    private Task AutorizarAsync(int clienteId, string motivo, string importeSql, string porcentajeSql) => Api.EjecutarSqlAsync($"""
        INSERT AutorizacionVenta(Motivo, ClienteId, CodigoHash, ImporteMaximo, PorcentajeMaximo, ExpiraDateUtc, CreateUserId)
        VALUES ('{motivo}', {clienteId}, CRYPT_GEN_RANDOM(32), {importeSql}, {porcentajeSql}, DATEADD(MINUTE, 15, SYSUTCDATETIME()), {Usuario});
        """, Ct);
}
