using Microsoft.Data.SqlClient;
using TestsIntegracion.Articulos;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Facturacion;

/// <summary>
/// Reglas que garantiza el esquema de facturación (DataBase/Tablas): renglones de concepto y de devolución, punto de
/// venta compartido entre sucursales, códigos de autorización de un solo uso, condiciones de venta y planes, importes e
/// impuestos de un comprobante, y semillas de los comprobantes fiscales.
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
            INSERT ComprobanteDetalle(ComprobanteId, Orden, TipoRenglon, ArticuloId, UnidadSimbolo, Descripcion, Cantidad, PrecioUnitario, TratamientoIVA, AlicuotaIVAId, AlicuotaIVA, CreateUserId)
            SELECT TOP 1 {facturaId}, 1, '{(conArticulo ? 'A' : 'C')}', {(conArticulo ? articuloId : "NULL")}, {unidadSql ?? "NULL"}, 'Prueba', 1, 100, 'G', Id, 21, {Usuario} FROM AlicuotaIVA;
            """, Ct));

        error.Message.ShouldContain("CK_ComprobanteDetalle_ArticuloUnidad");
    }

    /// <summary>Un reporte separa lo vendido del interés por la columna, nunca por el texto de la descripción.</summary>
    [Fact]
    public async Task Cada_renglon_dice_si_es_articulo_interes_o_concepto()
    {
        var (facturaId, articuloId) = await CrearFacturaAsync();
        await AgregarRenglonAsync(facturaId, orden: 1, articuloId, precio: 1000);
        await AgregarRenglonAsync(facturaId, orden: 2, articuloId: null, precio: 90, tipo: "I");
        await AgregarRenglonAsync(facturaId, orden: 3, articuloId: null, precio: 10, tipo: "I");
        await AgregarRenglonAsync(facturaId, orden: 4, articuloId: null, precio: 5, tipo: "C");

        var porTipo = await Api.EscalarAsync<string>($"""
            SELECT STRING_AGG(CONCAT(TipoRenglon, ':', CAST(Importe AS int)), ',') WITHIN GROUP (ORDER BY TipoRenglon)
            FROM (SELECT TipoRenglon, SUM(PrecioUnitario) AS Importe FROM ComprobanteDetalle
                  WHERE ComprobanteId = {facturaId} GROUP BY TipoRenglon) AS x;
            """, Ct);

        porTipo.ShouldBe("A:1000,C:5,I:100");
    }

    [Theory]
    [InlineData("A", false)]
    [InlineData("I", true)]
    [InlineData("C", true)]
    [InlineData("X", true)]
    [InlineData("X", false)]
    public async Task Solo_el_renglon_de_articulo_lleva_articulo(string tipo, bool conArticulo)
    {
        var (facturaId, articuloId) = await CrearFacturaAsync();

        var error = await Should.ThrowAsync<SqlException>(() =>
            AgregarRenglonAsync(facturaId, orden: 1, conArticulo ? articuloId : null, precio: 100, tipo: tipo));

        error.Message.ShouldContain("CK_ComprobanteDetalle_TipoRenglon");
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

    /// <summary>El límite es de una cuenta; el descuento, de una venta que puede ser de contado.</summary>
    [Theory]
    [InlineData("LIMITE_CREDITO", "NULL", "10", true)]
    [InlineData("DESCUENTO", "1000", "NULL", false)]
    [InlineData("LIMITE_CREDITO", "NULL", "NULL", true)]
    [InlineData("DESCUENTO", "NULL", "NULL", false)]
    [InlineData("LIMITE_CREDITO", "1000", "NULL", false)]
    [InlineData("DESCUENTO", "NULL", "10", true)]
    public async Task Una_autorizacion_lleva_el_tope_de_su_motivo_y_la_cuenta_solo_si_es_por_el_limite(
        string motivo, string importeSql, string porcentajeSql, bool conCuenta)
    {
        var clienteId = await CrearClienteAsync("AUT1", "2310101010");
        await AbrirCuentaAsync(clienteId);

        var error = await Should.ThrowAsync<SqlException>(() =>
            AutorizarAsync(clienteId, motivo, importeSql, porcentajeSql, conCuenta));

        error.Message.ShouldContain("CK_AutorizacionVenta_Tope");
    }

    [Theory]
    [InlineData("LIMITE_CREDITO", "80000", "NULL", "ImporteUsado = 80000")]
    [InlineData("DESCUENTO", "NULL", "10", "PorcentajeUsado = 7.5")]
    public async Task Una_autorizacion_usada_dice_en_que_comprobante_quien_cuando_y_cuanto(
        string motivo, string importeSql, string porcentajeSql, string usadoSql)
    {
        var facturaId = await CrearFacturaConAutorizacionAsync(motivo, importeSql, porcentajeSql);

        await UsarAutorizacionAsync(facturaId, usadoSql);

        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM AutorizacionVenta WHERE ComprobanteId = {facturaId}", Ct)).ShouldBe(1);
    }

    [Theory]
    [InlineData("LIMITE_CREDITO", "80000", "NULL", "ImporteUsado = NULL")]
    [InlineData("LIMITE_CREDITO", "80000", "NULL", "ImporteUsado = 0")]
    [InlineData("LIMITE_CREDITO", "80000", "NULL", "ImporteUsado = 80000.01")]
    [InlineData("LIMITE_CREDITO", "80000", "NULL", "PorcentajeUsado = 5")]
    [InlineData("LIMITE_CREDITO", "80000", "NULL", "ImporteUsado = 100, PorcentajeUsado = 5")]
    [InlineData("LIMITE_CREDITO", "80000", "NULL", "ImporteUsado = 100, UsadoUserId = NULL")]
    [InlineData("LIMITE_CREDITO", "80000", "NULL", "ImporteUsado = 100, UsadoDateUtc = NULL")]
    [InlineData("LIMITE_CREDITO", "80000", "NULL", "ImporteUsado = 100, ComprobanteId = NULL")]
    [InlineData("DESCUENTO", "NULL", "10", "PorcentajeUsado = NULL")]
    [InlineData("DESCUENTO", "NULL", "10", "PorcentajeUsado = 0")]
    [InlineData("DESCUENTO", "NULL", "10", "PorcentajeUsado = 10.01")]
    [InlineData("DESCUENTO", "NULL", "10", "ImporteUsado = 100")]
    public async Task El_uso_de_una_autorizacion_esta_completo_y_no_supera_su_tope(
        string motivo, string importeSql, string porcentajeSql, string usadoSql)
    {
        var facturaId = await CrearFacturaConAutorizacionAsync(motivo, importeSql, porcentajeSql);

        var error = await Should.ThrowAsync<SqlException>(() => UsarAutorizacionAsync(facturaId, usadoSql));

        error.Message.ShouldContain("CK_AutorizacionVenta_Uso");
    }

    [Fact]
    public async Task Una_autorizacion_anulada_dice_quien_y_cuando_y_ya_no_se_usa()
    {
        var facturaId = await CrearFacturaConAutorizacionAsync("LIMITE_CREDITO", "80000", "NULL");

        foreach (var incompleta in new[] { $"AnuladoUserId = {Usuario}", "AnuladoDateUtc = SYSUTCDATETIME()" })
            (await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync($"UPDATE AutorizacionVenta SET {incompleta}", Ct)))
                .Message.ShouldContain("CK_AutorizacionVenta_Anulacion");

        await Api.EjecutarSqlAsync($"UPDATE AutorizacionVenta SET AnuladoUserId = {Usuario}, AnuladoDateUtc = SYSUTCDATETIME()", Ct);
        (await Should.ThrowAsync<SqlException>(() => UsarAutorizacionAsync(facturaId, "ImporteUsado = 100")))
            .Message.ShouldContain("CK_AutorizacionVenta_Anulacion");
    }

    [Theory]
    [InlineData("NULL", "500000")]
    [InlineData("500000", "800000")]
    [InlineData("800000", "0")]
    [InlineData("800000", "NULL")]
    public async Task El_historial_guarda_cada_cambio_del_limite_de_credito(string anteriorSql, string nuevoSql)
    {
        await AbrirCuentaAsync(await CrearClienteAsync("LIM1", "2310101010"));

        await RegistrarCambioDeLimiteAsync(anteriorSql, nuevoSql);

        (await Api.EscalarAsync<int>($"""
            SELECT COUNT(*) FROM ClienteCuentaCorrienteLimiteCambio
            WHERE CreateUserId = {Usuario} AND ISNULL(LimiteAnterior, -1) = ISNULL({anteriorSql}, -1) AND ISNULL(LimiteNuevo, -1) = ISNULL({nuevoSql}, -1);
            """, Ct)).ShouldBe(1);
    }

    [Theory]
    [InlineData("NULL", "NULL", "CK_ClienteCuentaCorrienteLimiteCambio_Distinto")]
    [InlineData("500", "500", "CK_ClienteCuentaCorrienteLimiteCambio_Distinto")]
    [InlineData("-1", "500", "CK_ClienteCuentaCorrienteLimiteCambio_Limites")]
    [InlineData("500", "-1", "CK_ClienteCuentaCorrienteLimiteCambio_Limites")]
    public async Task El_historial_del_limite_no_admite_un_cambio_que_no_lo_es(string anteriorSql, string nuevoSql, string regla)
    {
        await AbrirCuentaAsync(await CrearClienteAsync("LIM1", "2310101010"));

        var error = await Should.ThrowAsync<SqlException>(() => RegistrarCambioDeLimiteAsync(anteriorSql, nuevoSql));

        error.Message.ShouldContain(regla);
    }

    [Fact]
    public async Task El_permiso_para_generar_codigos_de_autorizacion_viene_cargado() =>
        (await Api.EscalarAsync<string>("SELECT Modulo FROM Permiso WHERE Codigo = 'COMPROBANTES_AUTORIZAR' AND Activo = 1 AND IsDeleted = 0", Ct))
            .ShouldBe("Facturacion");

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

    /// <summary>Neto 100.000 al 21 % y al 10,5 %, con percepciones de dos provincias: el ejemplo acordado con el usuario.</summary>
    [Fact]
    public async Task Los_impuestos_de_una_venta_se_leen_por_alicuota_y_por_provincia()
    {
        var (facturaId, articuloId) = await CrearFacturaAsync();
        await PonerImportesAsync(facturaId, "SubTotal = 100000, NetoGravado = 100000, IVA = 18900, OtrosTributos = 5000, Total = 123900");
        await AgregarRenglonConIvaAsync(facturaId, orden: 1, articuloId, "G", alicuota: "21", neto: "50000", iva: "10500");
        await AgregarRenglonConIvaAsync(facturaId, orden: 2, articuloId, "G", alicuota: "21", neto: "30000", iva: "6300");
        await AgregarRenglonConIvaAsync(facturaId, orden: 3, articuloId, "G", alicuota: "10.5", neto: "20000", iva: "2100");
        await AgregarTributoAsync(facturaId, "PERCEPCION_IIBB", "01", alicuota: "3", importe: "3000");
        await AgregarTributoAsync(facturaId, "PERCEPCION_IIBB", "20", alicuota: "2", importe: "2000");

        var iva = await Api.EscalarAsync<string>($"""
            SELECT STRING_AGG(CONCAT(AlicuotaIVA, ':', Base, ':', Importe), ',') WITHIN GROUP (ORDER BY AlicuotaIVA DESC)
            FROM (SELECT AlicuotaIVA, SUM(Neto) AS Base, SUM(IVA) AS Importe FROM ComprobanteDetalle
                  WHERE ComprobanteId = {facturaId} GROUP BY AlicuotaIVA) AS x;
            """, Ct);
        var tributos = await Api.EscalarAsync<string>($"""
            SELECT STRING_AGG(CONCAT(t.Codigo, ':', p.Nombre COLLATE DATABASE_DEFAULT, ':', d.Importe), ',') WITHIN GROUP (ORDER BY d.Id)
            FROM DocumentoTributo d JOIN TipoTributo t ON t.Id = d.TipoTributoId JOIN Provincia p ON p.Id = d.ProvinciaId
            WHERE d.DocumentoId = {facturaId};
            """, Ct);

        iva.ShouldBe("21.00:80000.00:16800.00,10.50:20000.00:2100.00");
        tributos.ShouldBe("PERCEPCION_IIBB:Buenos Aires:3000.00,PERCEPCION_IIBB:Santa Fe:2000.00");
    }

    [Theory]
    [InlineData("SubTotal = 100, NetoGravado = 90, Total = 90", "CK_Comprobante_Neto")]
    [InlineData("SubTotal = 100, Descuento = 15, NetoGravado = 100, Total = 100", "CK_Comprobante_Neto")]
    [InlineData("SubTotal = 100, NetoGravado = 100, IVA = 21, Total = 100", "CK_Comprobante_Total")]
    [InlineData("SubTotal = 100, NetoGravado = 100, OtrosTributos = 3, Total = 100", "CK_Comprobante_Total")]
    [InlineData("SubTotal = 100, NetoGravado = 110, Exento = -10, Total = 100", "CK_Comprobante_Importes")]
    public async Task Los_importes_de_una_venta_tienen_que_cerrar(string importes, string regla)
    {
        var (facturaId, _) = await CrearFacturaAsync();

        var error = await Should.ThrowAsync<SqlException>(() => PonerImportesAsync(facturaId, importes));

        error.Message.ShouldContain(regla);
    }

    [Fact]
    public async Task El_neto_puede_repartirse_entre_gravado_no_gravado_y_exento()
    {
        var (facturaId, _) = await CrearFacturaAsync();

        await PonerImportesAsync(facturaId,
            "SubTotal = 200, Descuento = 20, NetoGravado = 100, NoGravado = 50, Exento = 30, IVA = 21, OtrosTributos = 3, Total = 204");

        (await Api.EscalarAsync<decimal>($"SELECT Total FROM Comprobante WHERE Id = {facturaId}", Ct)).ShouldBe(204m);
    }

    /// <summary>Un recibo cobra, no vende: no tiene condición de venta ni impuestos propios.</summary>
    [Fact]
    public async Task Un_recibo_lleva_solo_el_total()
    {
        var (reciboId, _) = await CrearFacturaAsync();

        await PonerImportesAsync(reciboId, "CondicionVentaId = NULL, Total = 500");

        (await Api.EscalarAsync<decimal>($"SELECT Total FROM Comprobante WHERE Id = {reciboId}", Ct)).ShouldBe(500m);
    }

    [Fact]
    public async Task La_misma_clave_de_emision_no_se_guarda_dos_veces()
    {
        var (facturaId, _) = await CrearFacturaAsync();
        var notaId = await CrearComprobanteAsync("NCB", numero: 1, facturaId);
        var clave = Guid.NewGuid();
        await PonerImportesAsync(facturaId, $"ClaveEmision = '{clave}'");

        var error = await Should.ThrowAsync<SqlException>(() => PonerImportesAsync(notaId, $"ClaveEmision = '{clave}'"));

        error.Message.ShouldContain("UX_Comprobante_ClaveEmision");
    }

    [Theory]
    [InlineData("E", "21", "0")]
    [InlineData("N", "0", "21")]
    public async Task Lo_exento_y_lo_no_gravado_no_llevan_IVA(string tratamiento, string alicuota, string iva)
    {
        var (facturaId, articuloId) = await CrearFacturaAsync();

        var error = await Should.ThrowAsync<SqlException>(() =>
            AgregarRenglonConIvaAsync(facturaId, orden: 1, articuloId, tratamiento, alicuota, neto: "100", iva));
        error.Message.ShouldContain("CK_ComprobanteDetalle_SinIVA");

        await AgregarRenglonConIvaAsync(facturaId, orden: 1, articuloId, tratamiento, alicuota: "0", neto: "100", iva: "0");
        (await Api.EscalarAsync<string>($"SELECT TratamientoIVA FROM ComprobanteDetalle WHERE ComprobanteId = {facturaId}", Ct)).ShouldBe(tratamiento);
    }

    [Fact]
    public async Task El_tratamiento_de_IVA_es_uno_de_los_tres()
    {
        var (facturaId, articuloId) = await CrearFacturaAsync();

        var renglon = await Should.ThrowAsync<SqlException>(() =>
            AgregarRenglonConIvaAsync(facturaId, orden: 1, articuloId, "X", alicuota: "0", neto: "100", iva: "0"));
        var articulo = await Should.ThrowAsync<SqlException>(() =>
            Api.EjecutarSqlAsync($"UPDATE Articulo SET TratamientoIVA = 'X' WHERE Id = {articuloId}", Ct));

        renglon.Message.ShouldContain("CK_ComprobanteDetalle_TratamientoIVA");
        articulo.Message.ShouldContain("CK_Articulo_TratamientoIVA");
    }

    [Fact]
    public async Task Un_articulo_nace_gravado()
    {
        var articuloId = await CrearArticuloAsync("FAC01");

        (await Api.EscalarAsync<string>($"SELECT TratamientoIVA FROM Articulo WHERE Id = {articuloId}", Ct)).ShouldBe("G");
    }

    [Theory]
    [InlineData("PERCEPCION_IIBB", "01")]
    [InlineData("PERCEPCION_IVA", null)]
    public async Task Un_tributo_no_se_repite_en_la_misma_jurisdiccion(string tipo, string? provincia)
    {
        var (facturaId, _) = await CrearFacturaAsync();
        await AgregarTributoAsync(facturaId, tipo, provincia, alicuota: "3", importe: "30");

        var error = await Should.ThrowAsync<SqlException>(() =>
            AgregarTributoAsync(facturaId, tipo, provincia, alicuota: "2", importe: "20"));

        error.Message.ShouldContain("UX_DocumentoTributo_Documento_Tipo_Provincia");
    }

    [Theory]
    [InlineData("3", "0", "CK_DocumentoTributo_Importe")]
    [InlineData("100.01", "30", "CK_DocumentoTributo_Alicuota")]
    [InlineData("-1", "30", "CK_DocumentoTributo_Alicuota")]
    public async Task Un_tributo_lleva_importe_y_una_alicuota_posible(string alicuota, string importe, string regla)
    {
        var (facturaId, _) = await CrearFacturaAsync();

        var error = await Should.ThrowAsync<SqlException>(() =>
            AgregarTributoAsync(facturaId, "PERCEPCION_IVA", provincia: null, alicuota, importe));

        error.Message.ShouldContain(regla);
    }

    [Fact]
    public async Task Las_semillas_traen_los_tipos_de_tributo_con_su_codigo_de_ARCA()
    {
        var tipos = await Api.EscalarAsync<string>("""
            SELECT STRING_AGG(CONCAT(Codigo, ':', CodigoArca, ':', CAST(RequiereProvincia AS int)), ',') WITHIN GROUP (ORDER BY CodigoArca)
            FROM TipoTributo WHERE Activo = 1 AND IsDeleted = 0;
            """, Ct);

        tipos.ShouldBe("IMPUESTO_NACIONAL:1:0,IMPUESTO_PROVINCIAL:2:1,IMPUESTO_MUNICIPAL:3:1,IMPUESTO_INTERNO:4:0,INGRESOS_BRUTOS:5:1,"
            + "PERCEPCION_IVA:6:0,PERCEPCION_IIBB:7:1,PERCEPCION_MUNICIPAL:8:1,OTRAS_PERCEPCIONES:9:0,PERCEPCION_IVA_NO_CATEGORIZADO:13:0,OTROS:99:0");
    }

    /// <summary>Contra la última tabla del manual WSFEv1. Con una letra o un código equivocados, ARCA rechaza la factura.</summary>
    [Fact]
    public async Task Las_semillas_traen_las_once_categorias_de_IVA_con_su_codigo_de_ARCA_y_su_letra()
    {
        var categorias = await Api.EscalarAsync<string>("""
            SELECT STRING_AGG(CONCAT(CodigoArca, ':', Codigo, ':', LetraFactura), ',') WITHIN GROUP (ORDER BY CodigoArca)
            FROM CategoriaIVA WHERE IsDeleted = 0;
            """, Ct);

        categorias.ShouldBe("1:RI:A,4:EX:B,5:CF:B,6:MO:A,7:NC:B,8:PE:B,9:CE:B,10:IL:B,13:MS:A,15:NA:B,16:MP:A");
    }

    [Theory]
    [InlineData("20, 'C'", "CK_CategoriaIVA_LetraFactura")]
    [InlineData("0, 'B'", "CK_CategoriaIVA_CodigoArca")]
    [InlineData("5, 'B'", "UX_CategoriaIVA_CodigoArca")]
    public async Task Una_categoria_de_IVA_lleva_un_codigo_de_ARCA_propio_y_letra_A_o_B(string arcaYLetra, string regla)
    {
        var error = await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync(
            $"INSERT CategoriaIVA(Codigo, Descripcion, CodigoArca, LetraFactura, CreateUserId) VALUES ('ZZ', 'Prueba', {arcaYLetra}, {Usuario})", Ct));

        error.Message.ShouldContain(regla);
    }

    [Fact]
    public async Task El_CUIT_se_repite_entre_consumidores_finales_pero_no_entre_los_demas()
    {
        int[] ids = [await CrearClienteAsync("C1", "2310101010"), await CrearClienteAsync("C2", "2310101011")];
        var repetir = $"UPDATE Cliente SET CUIT = (SELECT CUIT FROM Cliente WHERE Id = {ids[0]}) WHERE Id = {ids[1]}";

        (await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync(repetir, Ct))).Message.ShouldContain("UX_Cliente_CUIT");

        await Api.EjecutarSqlAsync($"UPDATE Cliente SET EsConsumidorFinal = 1; {repetir}", Ct);
        (await Api.EscalarAsync<int>("SELECT COUNT(DISTINCT CUIT) FROM Cliente", Ct)).ShouldBe(1);
    }

    private Task PonerImportesAsync(int comprobanteId, string importesSql) =>
        Api.EjecutarSqlAsync($"UPDATE Comprobante SET {importesSql} WHERE Id = {comprobanteId}", Ct);

    private Task AgregarRenglonConIvaAsync(
        int comprobanteId, int orden, int articuloId, string tratamiento, string alicuota, string neto, string iva) =>
        Api.EjecutarSqlAsync($"""
            INSERT ComprobanteDetalle(ComprobanteId, Orden, TipoRenglon, ArticuloId, UnidadSimbolo, Descripcion, Cantidad, PrecioUnitario, TratamientoIVA, AlicuotaIVAId, AlicuotaIVA, Neto, IVA, CreateUserId)
            SELECT TOP 1 {comprobanteId}, {orden}, 'A', {articuloId}, 'UN', 'Prueba', 1, {neto}, '{tratamiento}', Id, {alicuota}, {neto}, {iva}, {Usuario} FROM AlicuotaIVA;
            """, Ct);

    /// <summary>Tributo sobre una base de 100.000. La provincia va por su código; null = nacional.</summary>
    private Task AgregarTributoAsync(int documentoId, string tipo, string? provincia, string alicuota, string importe) =>
        Api.EjecutarSqlAsync($"""
            INSERT DocumentoTributo(DocumentoId, TipoTributoId, ProvinciaId, Descripcion, BaseImponible, Alicuota, Importe, CreateUserId)
            SELECT {documentoId}, Id, (SELECT Id FROM Provincia WHERE Codigo = '{provincia}'), 'Prueba', 100000, {alicuota}, {importe}, {Usuario}
            FROM TipoTributo WHERE Codigo = '{tipo}';
            """, Ct);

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

    /// <summary>Sin <paramref name="tipo"/>, el que corresponde: con artículo, "A"; sin él, un concepto.</summary>
    private Task AgregarRenglonAsync(
        int comprobanteId, int orden, int? articuloId, int precio, string origenSql = "NULL", string? tipo = null) =>
        Api.EjecutarSqlAsync($"""
            INSERT ComprobanteDetalle(ComprobanteId, Orden, TipoRenglon, ArticuloId, UnidadSimbolo, DetalleOrigenId, Descripcion, Cantidad, PrecioUnitario, TratamientoIVA, AlicuotaIVAId, AlicuotaIVA, CreateUserId)
            SELECT TOP 1 {comprobanteId}, {orden}, '{tipo ?? (articuloId is null ? "C" : "A")}', {articuloId?.ToString() ?? "NULL"}, {(articuloId is null ? "NULL" : "'UN'")}, {origenSql}, 'Prueba', 1, {precio}, 'G', Id, 21, {Usuario} FROM AlicuotaIVA;
            """, Ct);

    private static string RenglonSql(int comprobanteId, int orden) =>
        $"(SELECT Id FROM ComprobanteDetalle WHERE ComprobanteId = {comprobanteId} AND Orden = {orden})";

    private Task CrearPuntoVentaAsync(int numero) => Api.EjecutarSqlAsync(
        $"INSERT PuntoVenta(Numero, Descripcion, CreateUserId) VALUES ({numero}, 'Punto de venta de prueba', {Usuario})", Ct);

    private Task<int> ClienteDeAsync(int comprobanteId) =>
        Api.EscalarAsync<int>($"SELECT ClienteId FROM Comprobante WHERE Id = {comprobanteId}", Ct);

    private Task AbrirCuentaAsync(int clienteId) => Api.EjecutarSqlAsync(
        $"INSERT ClienteCuentaCorriente(ClienteId, MonedaId, CreateUserId) VALUES ({clienteId}, {Catalogos.PesosId}, {Usuario})", Ct);

    /// <summary>Una factura y un código sin usar para su cliente, con cuenta si el motivo es el límite.</summary>
    private async Task<int> CrearFacturaConAutorizacionAsync(string motivo, string importeSql, string porcentajeSql)
    {
        var (facturaId, _) = await CrearFacturaAsync();
        var clienteId = await ClienteDeAsync(facturaId);
        await AbrirCuentaAsync(clienteId);
        await AutorizarAsync(clienteId, motivo, importeSql, porcentajeSql, conCuenta: motivo == "LIMITE_CREDITO");
        return facturaId;
    }

    private Task AutorizarAsync(int clienteId, string motivo, string importeSql, string porcentajeSql, bool conCuenta) => Api.EjecutarSqlAsync($"""
        INSERT AutorizacionVenta(Motivo, ClienteId, ClienteCuentaCorrienteId, CodigoHash, ImporteMaximo, PorcentajeMaximo, ExpiraDateUtc, CreateUserId)
        VALUES ('{motivo}', {clienteId}, {(conCuenta ? "(SELECT Id FROM ClienteCuentaCorriente)" : "NULL")}, CRYPT_GEN_RANDOM(32),
            {importeSql}, {porcentajeSql}, DATEADD(MINUTE, 15, SYSUTCDATETIME()), {Usuario});
        """, Ct);

    /// <summary>Marca usada la única autorización del test. Lo que traiga <paramref name="usadoSql"/> pisa los datos completos.</summary>
    private Task UsarAutorizacionAsync(int facturaId, string usadoSql)
    {
        var completos = new[] { $"ComprobanteId = {facturaId}", $"UsadoUserId = {Usuario}", "UsadoDateUtc = SYSUTCDATETIME()" };
        var asignaciones = completos.Where(c => !usadoSql.Contains(c.Split(' ')[0])).Append(usadoSql);
        return Api.EjecutarSqlAsync($"UPDATE AutorizacionVenta SET {string.Join(", ", asignaciones)}", Ct);
    }

    private Task RegistrarCambioDeLimiteAsync(string anteriorSql, string nuevoSql) => Api.EjecutarSqlAsync($"""
        INSERT ClienteCuentaCorrienteLimiteCambio(ClienteCuentaCorrienteId, LimiteAnterior, LimiteNuevo, CreateUserId)
        SELECT Id, {anteriorSql}, {nuevoSql}, {Usuario} FROM ClienteCuentaCorriente;
        """, Ct);
}
