using System.Net;
using TestsIntegracion.Articulos;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Documentos;

/// <summary>
/// Numeración de documentos emitida por la API: el año entra en la identidad cuando el objeto corta por año, y un número
/// que ya está usado (contador desincronizado) se rechaza sin dejar nada grabado.
/// </summary>
public class NumeracionDocumentoTests(ApiFixture api) : PruebaArticulo(api)
{
    [Fact]
    public async Task Un_objeto_que_no_corta_por_anio_graba_el_documento_con_anio_0()
    {
        var pan = await CrearArticuloAsync("PAN01");

        var id = (await AjusteAsync(AjusteIngresoId, [Linea(pan, 1)])).Debe(HttpStatusCode.Created).Id;

        (await Api.EscalarAsync<short>($"SELECT Anio FROM Documento WHERE Id = {id}", Ct)).ShouldBe((short)0);
    }

    [Fact]
    public async Task Un_objeto_que_corta_por_anio_reinicia_el_numero_sin_chocar_con_el_del_anio_anterior()
    {
        // MOVIMIENTO_STOCK es una semilla que la limpieza no restaura: se cambia solo durante esta prueba.
        await Api.EjecutarSqlAsync("UPDATE SecuenciaObjeto SET CortaPorAnio = 1 WHERE Codigo = 'MOVIMIENTO_STOCK'", Ct);
        try
        {
            var pan = await CrearArticuloAsync("PAN01");
            (await AjusteAsync(AjusteIngresoId, [Linea(pan, 1)])).Debe(HttpStatusCode.Created);
            // Lo emitido pasa al año anterior: su serie y su documento.
            await Api.EjecutarSqlAsync("UPDATE SecuenciaNumerica SET Anio = Anio - 1; UPDATE Documento SET Anio = Anio - 1;", Ct);

            var movimiento = (await AjusteAsync(AjusteIngresoId, [Linea(pan, 1)])).Debe(HttpStatusCode.Created).Data;

            movimiento.GetProperty("numero").GetInt64().ShouldBe(1);
            // Dos documentos AJI 0001-1, cada uno con el año de su serie.
            (await Api.EscalarAsync<int>("""
                SELECT COUNT(DISTINCT d.Anio) FROM Documento d JOIN SecuenciaNumerica s ON s.Id = d.SecuenciaNumericaId
                WHERE d.Numero = 1 AND d.Anio = s.Anio AND s.Anio > 0
                """, Ct)).ShouldBe(2);
        }
        finally
        {
            await Api.EjecutarSqlAsync("UPDATE SecuenciaObjeto SET CortaPorAnio = 0 WHERE Codigo = 'MOVIMIENTO_STOCK'", Ct);
        }
    }

    [Fact]
    public async Task Un_numero_ya_usado_devuelve_409_y_no_graba_nada()
    {
        var pan = await CrearArticuloAsync("PAN01");
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 1)])).Debe(HttpStatusCode.Created);
        // Contador desincronizado: alguien lo volvió atrás a mano y el próximo número ya existe.
        await Api.EjecutarSqlAsync("UPDATE SecuenciaNumerica SET UltimoNumero = 0", Ct);

        var respuesta = (await AjusteAsync(AjusteIngresoId, [Linea(pan, 5)])).Debe(HttpStatusCode.Conflict, "DOC_NUMERO_EN_USO");

        respuesta.ToString().ShouldContain("0001-1");
        (await StockAsync(pan)).ShouldBe(1m);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Documento", Ct)).ShouldBe(1);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ArticuloKardex", Ct)).ShouldBe(1);
        (await Api.EscalarAsync<long>("SELECT UltimoNumero FROM SecuenciaNumerica", Ct)).ShouldBe(0);
    }
}
