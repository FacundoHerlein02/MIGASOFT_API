using System.Net;
using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.ListasPrecio;

/// <summary>Precios de una lista: carga y edición por lote (todo o nada), consulta paginada y baja con versión.</summary>
public class PreciosListaTests(ApiFixture api) : PruebaListaPrecio(api)
{
    private int _lista;
    private int _pan;
    private int _torta;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _lista = await CrearListaAsync("MAYO");
        _pan = await CrearArticuloAsync("PAN01", "Pan francés");
        _torta = await CrearArticuloAsync("TOR01", "Torta");
    }

    private Task<int> FilasAsync() => Api.EscalarAsync<int>("SELECT COUNT(*) FROM ListaPrecioDetalle", Ct);

    private Task<RespuestaApi> BajaAsync(int detalleId, string rowVersion) =>
        Api.DeleteAsync($"{RutaListas}/{_lista}/precios/{detalleId}?rowVersion={Uri.EscapeDataString(rowVersion)}", Ct);

    [Fact]
    public async Task Alta_carga_varios_precios_con_cuatro_decimales_y_no_toca_la_cabecera()
    {
        var version = (await ListaAsync(_lista)).GetProperty("rowVersion").GetString();

        var respuesta = (await AltaPreciosAsync(_lista, Nuevo(_torta, 0m), Nuevo(_pan, 1500.1234m))).Debe(HttpStatusCode.Created);

        respuesta.Data.GetArrayLength().ShouldBe(2);
        respuesta.RutaCreada.ShouldBe($"{RutaListas}/{_lista}/precios");
        var fila = await PrecioDeAsync(_lista, _pan);
        fila.GetProperty("precio").GetDecimal().ShouldBe(1500.1234m);
        fila.GetProperty("codigo").GetString().ShouldBe("PAN01");
        fila.GetProperty("descripcion").GetString().ShouldBe("Pan francés");
        fila.GetProperty("unidadMedidaSimbolo").GetString().ShouldNotBeNullOrEmpty();
        fila.GetProperty("rowVersion").GetString().ShouldNotBeNullOrEmpty();
        (await PrecioDeAsync(_lista, _torta)).GetProperty("precio").GetDecimal().ShouldBe(0m);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM ListaPrecioDetalle WHERE CreateUserId = {Operador}", Ct)).ShouldBe(2);
        (await ListaAsync(_lista)).GetProperty("rowVersion").GetString().ShouldBe(version);
    }

    [Fact]
    public async Task Alta_es_todo_o_nada_y_devuelve_todos_los_errores_juntos()
    {
        await CargarPrecioAsync(_lista, _pan, 100);

        var respuesta = (await AltaPreciosAsync(_lista, Nuevo(_torta, 50), Nuevo(_pan, 200), Nuevo(Inexistente, 10)))
            .Debe(HttpStatusCode.BadRequest, "LPR_REFERENCIA_INEXISTENTE", "LPR_PRECIO_DUPLICADO");

        respuesta.Cuerpo.GetRawText().ShouldContain("PAN01");
        (await FilasAsync()).ShouldBe(1);
        (await PrecioDeAsync(_lista, _pan)).GetProperty("precio").GetDecimal().ShouldBe(100m);
    }

    [Fact]
    public async Task Un_precio_mal_formado_devuelve_400_y_no_guarda_nada()
    {
        object[][] invalidos =
        [
            [],
            [Nuevo(_pan, -0.01m)],
            [Nuevo(_pan, 1.00001m)],
            [new { articuloId = _pan }],
            [Nuevo(_pan, 1), Nuevo(_pan, 2)],
            [.. Enumerable.Range(1, 201).Select(i => Nuevo(i, 1))]
        ];

        foreach (var precios in invalidos)
            (await AltaPreciosAsync(_lista, precios)).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

        (await FilasAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Una_fila_nula_en_el_lote_devuelve_400_y_no_guarda_las_demas()
    {
        (await AltaPreciosAsync(_lista, Nuevo(_pan, 1), null!)).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await FilasAsync()).ShouldBe(0);

        await CargarPrecioAsync(_lista, _pan, 100);
        var fila = await PrecioDeAsync(_lista, _pan);

        (await ModificarPreciosAsync(_lista, Editado(fila, 200), null!)).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await PrecioDeAsync(_lista, _pan)).GetProperty("precio").GetDecimal().ShouldBe(100m);
    }

    [Fact]
    public async Task La_consulta_pagina_filtra_por_codigo_o_descripcion_y_omite_articulos_dados_de_baja()
    {
        var alfajor = await CrearArticuloAsync("ALF01", "Alfajor");
        (await AltaPreciosAsync(_lista, Nuevo(_pan, 1), Nuevo(_torta, 2), Nuevo(alfajor, 3))).Debe(HttpStatusCode.Created);

        var primera = await PreciosAsync(_lista, "?pagina=1&tamanio=2");
        primera.GetProperty("total").GetInt32().ShouldBe(3);
        primera.GetProperty("items").EnumerateArray().Select(p => p.GetProperty("codigo").GetString()).ShouldBe(["ALF01", "PAN01"]);
        (await PreciosAsync(_lista, "?pagina=2&tamanio=2")).GetProperty("items").EnumerateArray()
            .Select(p => p.GetProperty("codigo").GetString()).ShouldBe(["TOR01"]);
        (await PreciosAsync(_lista, "?q=TOR")).GetProperty("items").GetArrayLength().ShouldBe(1);
        (await PreciosAsync(_lista, "?q=fran")).GetProperty("items").GetArrayLength().ShouldBe(1);

        await Api.EjecutarSqlAsync($"UPDATE Articulo SET IsDeleted = 1 WHERE Id = {_pan}", Ct);
        (await PreciosAsync(_lista)).GetProperty("total").GetInt32().ShouldBe(2);

        (await Api.GetAsync($"{RutaListas}/{_lista}/precios?tamanio=201", Ct)).Debe(HttpStatusCode.BadRequest, "GEN_PARAMETROS_INVALIDOS");
        (await Api.GetAsync($"{RutaListas}/{Inexistente}/precios", Ct)).Debe(HttpStatusCode.NotFound, "LPR_LISTA_NO_ENCONTRADA");
    }

    [Fact]
    public async Task Modificar_cambia_solo_las_filas_enviadas_y_devuelve_su_version_nueva()
    {
        (await AltaPreciosAsync(_lista, Nuevo(_pan, 100), Nuevo(_torta, 200))).Debe(HttpStatusCode.Created);
        var cabecera = (await ListaAsync(_lista)).GetProperty("rowVersion").GetString();
        var pan = await PrecioDeAsync(_lista, _pan);
        var torta = await PrecioDeAsync(_lista, _torta);

        var respuesta = (await ModificarPreciosAsync(_lista, Editado(pan, 150.5m))).Debe(HttpStatusCode.OK).Data;

        var devuelto = respuesta.EnumerateArray().Single();
        devuelto.GetProperty("precio").GetDecimal().ShouldBe(150.5m);
        var guardado = await PrecioDeAsync(_lista, _pan);
        guardado.GetProperty("precio").GetDecimal().ShouldBe(150.5m);
        guardado.GetProperty("rowVersion").GetString().ShouldBe(devuelto.GetProperty("rowVersion").GetString());
        guardado.GetProperty("rowVersion").GetString().ShouldNotBe(pan.GetProperty("rowVersion").GetString());
        (await PrecioDeAsync(_lista, _torta)).GetRawText().ShouldBe(torta.GetRawText());
        (await ListaAsync(_lista)).GetProperty("rowVersion").GetString().ShouldBe(cabecera);
        (await Api.EscalarAsync<int>($"SELECT UpdatedUserId FROM ListaPrecioDetalle WHERE ArticuloId = {_pan}", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task Un_conflicto_no_guarda_nada_y_nombra_cada_articulo_que_otro_cambio()
    {
        var alfajor = await CrearArticuloAsync("ALF01", "Alfajor");
        (await AltaPreciosAsync(_lista, Nuevo(_pan, 100), Nuevo(_torta, 200), Nuevo(alfajor, 300))).Debe(HttpStatusCode.Created);
        var pan = await PrecioDeAsync(_lista, _pan);
        var torta = await PrecioDeAsync(_lista, _torta);
        var limpio = await PrecioDeAsync(_lista, alfajor);
        (await ModificarPreciosAsync(_lista, Editado(pan, 101), Editado(torta, 201))).Debe(HttpStatusCode.OK);

        var conflicto = (await ModificarPreciosAsync(_lista, Editado(pan, 1), Editado(limpio, 2), Editado(torta, 3)))
            .Debe(HttpStatusCode.Conflict, "LPR_PRECIO_MODIFICADO", "LPR_PRECIO_MODIFICADO");

        var mensajes = conflicto.Cuerpo.GetProperty("errors").EnumerateArray().Select(e => e.GetProperty("message").GetString()!).ToArray();
        mensajes[0].ShouldContain("PAN01");
        mensajes[1].ShouldContain("TOR01");
        (await Api.EscalarAsync<decimal>("SELECT SUM(Precio) FROM ListaPrecioDetalle", Ct)).ShouldBe(101 + 201 + 300);
    }

    [Fact]
    public async Task Un_cambio_entre_la_validacion_y_el_guardado_tambien_se_rechaza()
    {
        await CargarPrecioAsync(_lista, _pan, 100);
        var fila = await PrecioDeAsync(_lista, _pan);
        await Api.EjecutarSqlAsync("UPDATE ListaPrecioDetalle SET Precio = 110", Ct);

        // Llama al repositorio con la versión vieja: es lo que pasa si otro guarda justo después de la validación.
        using var scope = Api.Servicios.CreateScope();
        var resultado = await scope.ServiceProvider.GetRequiredService<IPrecioRepository>().UpdateAsync(Operador, _lista,
            [new PrecioModificado(fila.GetProperty("detalleId").GetInt32(), 1, fila.GetProperty("rowVersion").GetBytesFromBase64())], Ct);

        resultado.Errors.ShouldBe([Errors.Generales.RegistroModificado]);
        (await Api.EscalarAsync<decimal>("SELECT Precio FROM ListaPrecioDetalle", Ct)).ShouldBe(110m);
    }

    [Fact]
    public async Task No_se_modifica_un_precio_de_otra_lista_ni_uno_dado_de_baja_ni_sin_version()
    {
        var otra = await CrearListaAsync("OTRA");
        await CargarPrecioAsync(otra, _pan, 100);
        await CargarPrecioAsync(_lista, _torta, 200);
        var ajeno = await PrecioDeAsync(otra, _pan);
        var borrado = await PrecioDeAsync(_lista, _torta);
        (await BajaAsync(borrado.GetProperty("detalleId").GetInt32(), borrado.GetProperty("rowVersion").GetString()!)).Debe(HttpStatusCode.OK);

        (await ModificarPreciosAsync(_lista, Editado(ajeno, 1), Editado(borrado, 1)))
            .Debe(HttpStatusCode.NotFound, "LPR_PRECIO_NO_ENCONTRADO", "LPR_PRECIO_NO_ENCONTRADO");
        (await ModificarPreciosAsync(otra, new { detalleId = ajeno.GetProperty("detalleId").GetInt32(), precio = 1 }))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await ModificarPreciosAsync(otra, Editado(ajeno, 1), Editado(ajeno, 2))).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

        (await PrecioDeAsync(otra, _pan)).GetProperty("precio").GetDecimal().ShouldBe(100m);
    }

    [Fact]
    public async Task Baja_quita_el_precio_con_su_version_y_permite_volver_a_cargarlo()
    {
        await CargarPrecioAsync(_lista, _pan, 100);
        var vieja = await PrecioDeAsync(_lista, _pan);
        (await ModificarPreciosAsync(_lista, Editado(vieja, 120))).Debe(HttpStatusCode.OK);
        var id = vieja.GetProperty("detalleId").GetInt32();
        var actual = (await PrecioDeAsync(_lista, _pan)).GetProperty("rowVersion").GetString()!;

        (await Api.DeleteAsync($"{RutaListas}/{_lista}/precios/{id}", Ct)).Debe(HttpStatusCode.BadRequest, "GEN_VERSION_REQUERIDA");
        (await BajaAsync(id, vieja.GetProperty("rowVersion").GetString()!)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await BajaAsync(id, actual)).Debe(HttpStatusCode.OK);
        (await BajaAsync(id, actual)).Debe(HttpStatusCode.NotFound, "LPR_PRECIO_NO_ENCONTRADO");

        (await PreciosAsync(_lista)).GetProperty("total").GetInt32().ShouldBe(0);
        await CargarPrecioAsync(_lista, _pan, 130);
    }
}
