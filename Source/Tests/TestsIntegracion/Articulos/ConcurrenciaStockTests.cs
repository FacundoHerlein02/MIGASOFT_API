using System.Net;
using Microsoft.Data.SqlClient;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Articulos;

/// <summary>
/// Pedidos simultáneos contra la API real: la numeración no repite números aunque la serie se cree en ese momento,
/// dos egresos que juntos no entran nunca dejan el stock negativo, las transferencias bloquean el stock en orden de
/// sucursal y dos pedidos que crean a la vez la misma fila de stock suman los dos.
/// </summary>
public class ConcurrenciaStockTests(ApiFixture api) : PruebaArticulo(api)
{
    [Fact]
    public async Task Ingresos_simultaneos_sobre_una_serie_nueva_toman_numeros_distintos()
    {
        var pan = await CrearArticuloAsync("PAN01");

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => AjusteAsync(AjusteIngresoId, [Linea(pan, 1)])));

        respuestas.Select(r => r.Debe(HttpStatusCode.Created).Data.GetProperty("numero").GetInt64()).Order()
            .ShouldBe([1L, 2L, 3L, 4L, 5L]);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM SecuenciaNumerica", Ct)).ShouldBe(1);
        (await StockAsync(pan)).ShouldBe(5m);
    }

    [Fact]
    public async Task Dos_egresos_simultaneos_que_juntos_no_entran_registran_solo_uno()
    {
        var pan = await CrearArticuloAsync("PAN01");
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 10)])).Debe(HttpStatusCode.Created);

        var respuestas = await Task.WhenAll(AjusteAsync(AjusteEgresoId, [Linea(pan, 6)]), AjusteAsync(AjusteEgresoId, [Linea(pan, 6)]));

        respuestas.Select(r => r.Status).Order().ShouldBe([HttpStatusCode.Created, HttpStatusCode.UnprocessableEntity]);
        (await StockAsync(pan)).ShouldBe(4m);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Documento WHERE TipoComprobanteId = {AjusteEgresoId}", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Una_emision_sin_confirmar_en_una_sucursal_no_frena_a_otra_y_si_a_la_misma()
    {
        var pan = await CrearArticuloAsync("PAN01");
        var otraSucursal = await CrearSucursalAsync();
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 1)])).Debe(HttpStatusCode.Created);

        // Emisión de la sucursal 1 a medio camino, con los bloqueos de una real: tomó el número, grabó el documento
        // y sumó stock, sin confirmar. Al salir, el using deshace la transacción aunque el test falle.
        await using var conexion = new SqlConnection(Api.Cadena);
        await conexion.OpenAsync(Ct);
        await using var enCurso = (SqlTransaction)await conexion.BeginTransactionAsync(Ct);
        await using (var comando = new SqlCommand($"""
            UPDATE SecuenciaNumerica SET UltimoNumero = UltimoNumero + 1 WHERE SucursalId = {Catalogos.SucursalId};
            INSERT Documento(TipoComprobanteId, SecuenciaNumericaId, SucursalId, Prefijo, Numero, Fecha, CreateUserId)
            SELECT TipoComprobanteId, Id, SucursalId, Prefijo, UltimoNumero, CAST(SYSDATETIME() AS date), 1
            FROM SecuenciaNumerica WHERE SucursalId = {Catalogos.SucursalId};
            UPDATE ArticuloStock SET Stock = Stock + 1 WHERE SucursalId = {Catalogos.SucursalId};
            """, conexion, enCurso))
            await comando.ExecuteNonQueryAsync(Ct);

        // La otra sucursal emite el mismo tipo y el mismo artículo sin esperar: su serie y su stock son otras filas.
        var deOtraSucursal = (await AjusteAsync(AjusteIngresoId, [Linea(pan, 2)], sucursalId: otraSucursal)
            .WaitAsync(TimeSpan.FromSeconds(10), Ct)).Debe(HttpStatusCode.Created).Data;
        $"{deOtraSucursal.GetProperty("prefijo").GetString()}-{deOtraSucursal.GetProperty("numero").GetInt64()}".ShouldBe("0002-1");

        // Control: la misma serie sí espera. Si esto no frenara, el test no podría detectar un bloqueo.
        var deLaMisma = AjusteAsync(AjusteIngresoId, [Linea(pan, 1)]);
        (await Task.WhenAny(deLaMisma, Task.Delay(TimeSpan.FromSeconds(2), Ct))).ShouldNotBe(deLaMisma);
        await enCurso.RollbackAsync(Ct);

        // Deshecha la emisión en curso, su número quedó libre y lo toma la que esperaba.
        (await deLaMisma.WaitAsync(TimeSpan.FromSeconds(10), Ct)).Debe(HttpStatusCode.Created).Data
            .GetProperty("numero").GetInt64().ShouldBe(2);
        (await StockAsync(pan)).ShouldBe(2m);
        (await StockAsync(pan, otraSucursal)).ShouldBe(2m);
    }

    [Fact]
    public async Task Una_transferencia_bloquea_primero_el_stock_de_la_sucursal_de_Id_menor_aunque_sea_el_destino()
    {
        var pan = await CrearArticuloAsync("PAN01");
        var otraSucursal = await CrearSucursalAsync();
        otraSucursal.ShouldBeGreaterThan(Catalogos.SucursalId);
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 5)])).Debe(HttpStatusCode.Created);
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 5)], sucursalId: otraSucursal)).Debe(HttpStatusCode.Created);

        // Otra transacción tiene bloqueado el stock de la sucursal de Id menor y no confirma.
        await using var conexion = new SqlConnection(Api.Cadena);
        await conexion.OpenAsync(Ct);
        await using var enCurso = (SqlTransaction)await conexion.BeginTransactionAsync(Ct);
        await EjecutarAsync(conexion, enCurso, $"UPDATE ArticuloStock SET Stock = Stock + 1 WHERE SucursalId = {Catalogos.SucursalId}");

        // La transferencia sale de la sucursal de Id mayor y entra en la de Id menor: espera esa fila.
        var transferencia = TransferenciaAsync(Catalogos.SucursalId, [Linea(pan, 2)], sucursalOrigenId: otraSucursal);
        (await Task.WhenAny(transferencia, Task.Delay(TimeSpan.FromSeconds(2), Ct))).ShouldNotBe(transferencia);

        // Mientras espera, todavía no tocó el stock de su origen. Si lo hubiera bloqueado antes, este UPDATE esperaría a la
        // transferencia y la transferencia a él: un deadlock. El tope de espera lo convierte en un error del test.
        await Should.NotThrowAsync(() => EjecutarAsync(conexion, enCurso,
            $"SET LOCK_TIMEOUT 1000; UPDATE ArticuloStock SET Stock = Stock + 1 WHERE SucursalId = {otraSucursal}"));
        await enCurso.RollbackAsync(Ct);

        (await transferencia.WaitAsync(TimeSpan.FromSeconds(10), Ct)).Debe(HttpStatusCode.Created);
        (await StockAsync(pan)).ShouldBe(7m);
        (await StockAsync(pan, otraSucursal)).ShouldBe(3m);
    }

    [Fact]
    public async Task Transferencias_cruzadas_simultaneas_terminan_todas_sin_trabarse()
    {
        var pan = await CrearArticuloAsync("PAN01");
        var miga = await CrearArticuloAsync("MIG01", "Pan de miga");
        var otraSucursal = await CrearSucursalAsync();
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 20), Linea(miga, 20)])).Debe(HttpStatusCode.Created);
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 20), Linea(miga, 20)], sucursalId: otraSucursal)).Debe(HttpStatusCode.Created);

        var idas = Enumerable.Range(0, 5).Select(_ => TransferenciaAsync(otraSucursal, [Linea(miga, 1), Linea(pan, 1)]));
        var vueltas = Enumerable.Range(0, 5).Select(_ =>
            TransferenciaAsync(Catalogos.SucursalId, [Linea(pan, 1), Linea(miga, 1)], sucursalOrigenId: otraSucursal));
        var respuestas = await Task.WhenAll(idas.Concat(vueltas));

        respuestas.ShouldAllBe(r => r.Status == HttpStatusCode.Created, string.Join(Environment.NewLine, respuestas));
        (await StockAsync(pan)).ShouldBe(20m);
        (await StockAsync(miga, otraSucursal)).ShouldBe(20m);
        (await Api.EscalarAsync<int>(
            $"SELECT COUNT(*) FROM Documento WHERE TipoComprobanteId IN ({TransferenciaSalidaId}, {TransferenciaEntradaId})", Ct)).ShouldBe(20);
    }

    [Fact]
    public async Task Una_entrada_y_un_ingreso_que_crean_a_la_vez_la_fila_de_stock_suman_los_dos()
    {
        var pan = await CrearArticuloAsync("PAN01");
        var otraSucursal = await CrearSucursalAsync();
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 10)])).Debe(HttpStatusCode.Created);

        // Una emisión en curso creó la fila de stock del artículo en la otra sucursal y no confirma.
        await using var conexion = new SqlConnection(Api.Cadena);
        await conexion.OpenAsync(Ct);
        await using var enCurso = (SqlTransaction)await conexion.BeginTransactionAsync(Ct);
        await EjecutarAsync(conexion, enCurso,
            $"INSERT ArticuloStock(SucursalId, ArticuloId, Stock, CreateUserId) VALUES ({otraSucursal}, {pan}, 1, {Usuario})");

        // La entrada de una transferencia y un ingreso manual (series distintas) se quedan esperando esa fila.
        var entrada = TransferenciaAsync(otraSucursal, [Linea(pan, 4)]);
        var ingreso = AjusteAsync(AjusteIngresoId, [Linea(pan, 3)], sucursalId: otraSucursal);
        await Task.WhenAny(Task.WhenAll(entrada, ingreso), Task.Delay(TimeSpan.FromSeconds(2), Ct));
        entrada.IsCompleted.ShouldBeFalse();
        ingreso.IsCompleted.ShouldBeFalse();

        // Al deshacerse, la fila desaparece: los dos la encuentran vacía a la vez y los dos intentan crearla.
        await enCurso.RollbackAsync(Ct);

        (await entrada.WaitAsync(TimeSpan.FromSeconds(10), Ct)).Debe(HttpStatusCode.Created);
        (await ingreso.WaitAsync(TimeSpan.FromSeconds(10), Ct)).Debe(HttpStatusCode.Created);
        (await StockAsync(pan, otraSucursal)).ShouldBe(7m);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM ArticuloStock WHERE SucursalId = {otraSucursal}", Ct)).ShouldBe(1);
        (await StockAsync(pan)).ShouldBe(6m);
    }

    private async Task EjecutarAsync(SqlConnection conexion, SqlTransaction transaccion, string sql)
    {
        await using var comando = new SqlCommand(sql, conexion, transaccion);
        await comando.ExecuteNonQueryAsync(Ct);
    }
}
