using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Articulos;

/// <summary>
/// PUT del artículo con el estado final: códigos con Id se modifican, sin Id se insertan y los ausentes se dan de baja.
/// Protegido por el RowVersion del artículo. La unidad y el control de stock dependen de lo ya registrado.
/// </summary>
public class ModificacionArticuloTests(ApiFixture api) : PruebaArticulo(api)
{
    [Fact]
    public async Task Sincroniza_los_codigos_y_devuelve_una_version_nueva()
    {
        var antes = await CrearAsync("PAN01", CodigoBarras("7790001"), CodigoBarras("7790002"));
        var primero = IdDelCodigo(antes, "7790001");
        var segundo = IdDelCodigo(antes, "7790002");

        // El primero cambia a interno, el segundo se quita y se agrega uno nuevo.
        var despues = (await ModificarAsync(antes,
            [CodigoBarras("7790001", primero, esInterno: true), CodigoBarras("7790003")],
            descripcion: "Pan francés grande")).Debe(HttpStatusCode.OK).Data;

        despues.GetProperty("descripcion").GetString().ShouldBe("Pan francés grande");
        despues.GetProperty("rowVersion").GetString().ShouldNotBe(antes.GetProperty("rowVersion").GetString());
        despues.GetProperty("codigos").EnumerateArray()
            .Select(c => $"{c.GetProperty("codigo").GetString()}:{c.GetProperty("esInterno").GetBoolean()}")
            .ShouldBe(["7790001:True", "7790003:False"]);
        IdDelCodigo(despues, "7790001").ShouldBe(primero);
        (await Api.EscalarAsync<string>(
            $"SELECT CONCAT(CAST(IsDeleted AS int), ':', DeletedUserId) FROM ArticuloCodigo WHERE Id = {segundo}", Ct)).ShouldBe("1:2");
    }

    [Fact]
    public async Task Quitar_un_codigo_y_volver_a_cargarlo_como_nuevo_en_el_mismo_put_funciona()
    {
        var antes = await CrearAsync("PAN01", CodigoBarras("7790001"));

        var despues = (await ModificarAsync(antes, [CodigoBarras("7790001")])).Debe(HttpStatusCode.OK).Data;

        IdDelCodigo(despues, "7790001").ShouldNotBe(IdDelCodigo(antes, "7790001"));
    }

    [Fact]
    public async Task Con_una_version_vieja_devuelve_409_y_no_cambia_nada()
    {
        var original = await CrearAsync("PAN01");
        (await ModificarAsync(original, [], descripcion: "Primera")).Debe(HttpStatusCode.OK);

        (await ModificarAsync(original, [], descripcion: "Segunda")).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await DetalleAsync(original.GetProperty("id").GetInt32())).GetProperty("descripcion").GetString().ShouldBe("Primera");
    }

    [Fact]
    public async Task Un_codigo_de_otro_articulo_devuelve_400()
    {
        var otro = await CrearAsync("PAN02", CodigoBarras("7790002"));
        var articulo = await CrearAsync("PAN01");

        (await ModificarAsync(articulo, [CodigoBarras("robado", IdDelCodigo(otro, "7790002"))]))
            .Debe(HttpStatusCode.BadRequest, "ART_FILA_INVALIDA");
    }

    [Fact]
    public async Task Cambiar_la_unidad_de_un_articulo_con_movimientos_devuelve_422()
    {
        var articulo = await CrearAsync("PAN01");
        await CargarMovimientoAsync(articulo.GetProperty("id").GetInt32());

        (await ModificarAsync(articulo, [], unidadMedidaId: UnidadId))
            .Debe(HttpStatusCode.UnprocessableEntity, "ART_UNIDAD_CON_MOVIMIENTOS");
    }

    [Fact]
    public async Task Sin_movimientos_la_unidad_se_puede_cambiar()
    {
        var articulo = await CrearAsync("PAN01");

        (await ModificarAsync(articulo, [], unidadMedidaId: UnidadId)).Debe(HttpStatusCode.OK)
            .Data.GetProperty("unidadMedidaId").GetInt32().ShouldBe(UnidadId);
    }

    [Fact]
    public async Task Dejar_de_controlar_stock_con_stock_devuelve_422()
    {
        var articulo = await CrearAsync("PAN01");
        await CargarStockAsync(articulo.GetProperty("id").GetInt32(), 2.5m);

        (await ModificarAsync(articulo, [], controlaStock: false))
            .Debe(HttpStatusCode.UnprocessableEntity, "ART_CONTROL_STOCK_CON_STOCK");
    }

    [Fact]
    public async Task Con_stock_en_cero_puede_dejar_de_controlar_stock()
    {
        var articulo = await CrearAsync("PAN01");
        await CargarStockAsync(articulo.GetProperty("id").GetInt32(), 0);

        (await ModificarAsync(articulo, [], controlaStock: false)).Debe(HttpStatusCode.OK)
            .Data.GetProperty("controlaStock").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task Si_su_unidad_se_desactivo_despues_el_articulo_se_sigue_pudiendo_editar() =>
        await ConFilasTemporalesAsync(
            $"INSERT UnidadMedida(Descripcion, Simbolo, Activo, CreateUserId) VALUES ('Docena', 'DOC', 1, {Usuario});",
            // El artículo apunta a la unidad: se borra antes que ella.
            """
            DELETE ArticuloCodigo WHERE ArticuloId IN (SELECT a.Id FROM Articulo a JOIN UnidadMedida u ON u.Id = a.UnidadMedidaId WHERE u.Simbolo = 'DOC');
            DELETE Articulo WHERE UnidadMedidaId IN (SELECT Id FROM UnidadMedida WHERE Simbolo = 'DOC');
            DELETE UnidadMedida WHERE Simbolo = 'DOC';
            """,
            async () =>
            {
                var docena = await Api.EscalarAsync<int>("SELECT Id FROM UnidadMedida WHERE Simbolo = 'DOC'", Ct);
                var articulo = (await AltaAsync(Alta("FAC01", unidadMedidaId: docena))).Debe(HttpStatusCode.Created).Data;
                await Api.EjecutarSqlAsync("UPDATE UnidadMedida SET Activo = 0 WHERE Simbolo = 'DOC';", Ct);

                (await ModificarAsync(articulo, [], descripcion: "Facturas surtidas")).Debe(HttpStatusCode.OK);
            });
}
