using System.Net;
using BizCore.Interfaces;
using BizCore.Results;
using BizDocumentos.Commands;
using BizDocumentos.Domain;
using BizDocumentos.QueryResults;
using BizDocumentos.UseCases;
using Microsoft.Extensions.DependencyInjection;
using TestsIntegracion.Articulos;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Documentos;

/// <summary>
/// Numeración fiscal contra la base real: un contador por punto de venta y tipo, compartido por las sucursales, sin
/// repetir ni saltear números aunque se emita a la vez, se deshaga una emisión o alguien toque el contador. Todavía no
/// hay endpoint que emita comprobantes, así que se llama al emisor como lo va a hacer el caso de uso: dentro de la
/// transacción de IUnitOfWork.
/// </summary>
public class NumeracionFiscalTests(ApiFixture api) : PruebaArticulo(api)
{
    private static readonly DateOnly Hoy = new(2026, 12, 10);
    private static readonly AppError ErrorPosterior = Errors.Articulos.StockInsuficiente("PAN01", "Pan francés");

    private int _facturaA;
    private int _facturaB;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _facturaA = await Api.EscalarAsync<int>("SELECT Id FROM TipoComprobante WHERE Codigo = 'FACTA'", Ct);
        _facturaB = await Api.EscalarAsync<int>("SELECT Id FROM TipoComprobante WHERE Codigo = 'FACTB'", Ct);
    }

    /// <summary>
    /// Emite como un caso de uso. antesDeTerminar corre con el documento ya grabado y sin confirmar; si devuelve un error,
    /// la transacción se deshace.
    /// </summary>
    private async Task<Result<DocumentoEmitido>> EmitirAsync(
        int sucursalId, int? tipoId = null, DateOnly? fecha = null, Func<Task<AppError?>>? antesDeTerminar = null)
    {
        await using var scope = Api.Servicios.CreateAsyncScope();
        var emisor = scope.ServiceProvider.GetRequiredService<EmisorDocumentos>();

        return await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().ExecuteInTransactionAsync(async token =>
        {
            var emitido = await emisor.EmitirAsync(Emision(sucursalId, tipoId, fecha), token);
            if (emitido.IsSuccess && antesDeTerminar is not null && await antesDeTerminar() is { } error)
                return Result<DocumentoEmitido>.Failure(error);
            return emitido;
        }, Ct);
    }

    private EmisionDocumento Emision(int sucursalId, int? tipoId = null, DateOnly? fecha = null) =>
        new(Usuario, ObjetosSecuencia.Comprobante, tipoId ?? _facturaB, sucursalId, fecha ?? Hoy, null);

    private async Task<string> NumeroAsync(int sucursalId, int? tipoId = null, DateOnly? fecha = null)
    {
        var emitido = await EmitirAsync(sucursalId, tipoId, fecha);
        emitido.Errors.ShouldBeEmpty();
        return $"{emitido.Value!.Encabezado}-{emitido.Value.Numero}";
    }

    private Task<int> CrearPuntoAsync(int numero) => Api.EscalarAsync<int>($"""
        INSERT PuntoVenta(Numero, Descripcion, CreateUserId) VALUES ({numero}, 'Punto {numero}', {Usuario});
        SELECT CAST(SCOPE_IDENTITY() AS int);
        """, Ct);

    private Task AsignarAsync(int puntoVentaId, params int[] sucursales) =>
        Api.EjecutarSqlAsync($"UPDATE Sucursal SET PuntoVentaId = {puntoVentaId} WHERE Id IN ({string.Join(",", sucursales)})", Ct);

    /// <summary>La sucursal de los catálogos y otra, las dos con el punto de venta 1.</summary>
    private async Task<(int Una, int Otra, int PuntoId)> DosSucursalesAsync()
    {
        var otra = await CrearSucursalAsync();
        var punto = await CrearPuntoAsync(1);
        await AsignarAsync(punto, Catalogos.SucursalId, otra);
        return (Catalogos.SucursalId, otra, punto);
    }

    private Task<string> GrabadosAsync() => Api.EscalarAsync<string>(
        "SELECT ISNULL(STRING_AGG(CONCAT(PuntoVenta, '-', Numero), ',') WITHIN GROUP (ORDER BY PuntoVenta, Numero), '') FROM Documento", Ct);

    private Task<long> ContadorAsync() => Api.EscalarAsync<long>("SELECT UltimoNumero FROM SecuenciaNumerica", Ct);

    [Fact]
    public async Task Dos_sucursales_con_el_mismo_punto_de_venta_comparten_el_contador()
    {
        var (una, otra, _) = await DosSucursalesAsync();

        (await NumeroAsync(una)).ShouldBe("0001-1");
        (await NumeroAsync(otra)).ShouldBe("0001-2");
        (await NumeroAsync(una)).ShouldBe("0001-3");

        // Una sola serie, global; cada documento conserva la sucursal que lo emitió.
        (await Api.EscalarAsync<string>("""
            SELECT CONCAT(o.Codigo, '|', ISNULL(CAST(s.SucursalId AS varchar), 'global'), '|', s.PuntoVenta, '|', ISNULL(s.Prefijo, '-'), '|', s.Anio, '|', s.UltimoNumero)
            FROM SecuenciaNumerica s JOIN SecuenciaObjeto o ON o.Id = s.ObjetoId
            """, Ct)).ShouldBe("COMPROBANTE|global|1|-|0|3");
        (await Api.EscalarAsync<string>(
            "SELECT STRING_AGG(CONCAT(SucursalId, ':', PuntoVenta, ':', ISNULL(Prefijo, '-'), ':', Anio), ',') WITHIN GROUP (ORDER BY Numero) FROM Documento", Ct))
            .ShouldBe($"{una}:1:-:0,{otra}:1:-:0,{una}:1:-:0");
    }

    [Fact]
    public async Task Cada_tipo_y_cada_punto_de_venta_tienen_su_contador()
    {
        var otra = await CrearSucursalAsync();
        await AsignarAsync(await CrearPuntoAsync(1), Catalogos.SucursalId);
        await AsignarAsync(await CrearPuntoAsync(2), otra);

        (await NumeroAsync(Catalogos.SucursalId, _facturaB)).ShouldBe("0001-1");
        (await NumeroAsync(Catalogos.SucursalId, _facturaB)).ShouldBe("0001-2");
        (await NumeroAsync(Catalogos.SucursalId, _facturaA)).ShouldBe("0001-1");
        (await NumeroAsync(otra, _facturaB)).ShouldBe("0002-1");
    }

    [Fact]
    public async Task Al_cambiar_de_punto_de_venta_lo_emitido_conserva_el_suyo()
    {
        await AsignarAsync(await CrearPuntoAsync(1), Catalogos.SucursalId);
        await NumeroAsync(Catalogos.SucursalId);
        await AsignarAsync(await CrearPuntoAsync(2), Catalogos.SucursalId);

        (await NumeroAsync(Catalogos.SucursalId)).ShouldBe("0002-1");
        (await GrabadosAsync()).ShouldBe("1-1,2-1");
    }

    [Fact]
    public async Task Emisiones_simultaneas_de_dos_sucursales_sobre_una_serie_nueva_dan_numeros_seguidos_aunque_algunas_se_deshagan()
    {
        var (una, otra, _) = await DosSucursalesAsync();

        // Una de cada cuatro falla después de tomar su número.
        var emisiones = await Task.WhenAll(Enumerable.Range(0, 24).Select(i => EmitirAsync(
            i % 2 == 0 ? una : otra,
            antesDeTerminar: i % 4 == 3 ? () => Task.FromResult<AppError?>(ErrorPosterior) : null)));

        emisiones.Where(e => e.IsSuccess).Select(e => e.Value!.Numero).Order()
            .ShouldBe(Enumerable.Range(1, 18).Select(n => (long)n));
        emisiones.Where(e => !e.IsSuccess).Select(e => e.Errors.Single()).ShouldAllBe(e => e == ErrorPosterior);
        (await GrabadosAsync()).ShouldBe(string.Join(",", Enumerable.Range(1, 18).Select(n => $"1-{n}")));
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM SecuenciaNumerica", Ct)).ShouldBe(1);
        (await ContadorAsync()).ShouldBe(18);
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 2)]
    public async Task Otra_sucursal_espera_a_la_emision_en_curso_y_toma_el_numero_que_corresponde(bool confirma, long esperado)
    {
        var (una, otra, _) = await DosSucursalesAsync();
        await NumeroAsync(una);
        using var enCurso = new EmisionDetenida();

        var primera = EmitirAsync(una, antesDeTerminar: enCurso.DetenerAsync);
        await enCurso.Grabada.WaitAsync(TimeSpan.FromSeconds(10), Ct);
        var segunda = EmitirAsync(otra);
        (await Task.WhenAny(segunda, Task.Delay(TimeSpan.FromSeconds(1), Ct))).ShouldNotBe(segunda);
        enCurso.Seguir(confirma ? null : ErrorPosterior);

        (await primera.WaitAsync(TimeSpan.FromSeconds(10), Ct)).IsSuccess.ShouldBe(confirma);
        (await segunda.WaitAsync(TimeSpan.FromSeconds(10), Ct)).Value!.Numero.ShouldBe(esperado);
    }

    [Fact]
    public async Task Sin_punto_de_venta_o_con_uno_inactivo_o_dado_de_baja_no_se_emite()
    {
        (await EmitirAsync(Catalogos.SucursalId)).Errors.Single().Code.ShouldBe("DOC_SUCURSAL_SIN_PUNTO_VENTA");

        var punto = await CrearPuntoAsync(1);
        await AsignarAsync(punto, Catalogos.SucursalId);
        foreach (var estado in new[] { "Activo = 0", "Activo = 1, IsDeleted = 1" })
        {
            await Api.EjecutarSqlAsync($"UPDATE PuntoVenta SET {estado}", Ct);
            (await EmitirAsync(Catalogos.SucursalId)).Errors.Single().Code.ShouldBe("DOC_PUNTO_VENTA_INACTIVO");
        }

        (await GrabadosAsync()).ShouldBeEmpty();
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM SecuenciaNumerica", Ct)).ShouldBe(0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(50)]
    public async Task Con_el_contador_atrasado_o_adelantado_no_se_emite_y_todo_queda_como_estaba(int contador)
    {
        await AsignarAsync(await CrearPuntoAsync(1), Catalogos.SucursalId);
        await NumeroAsync(Catalogos.SucursalId);
        await NumeroAsync(Catalogos.SucursalId);
        await Api.EjecutarSqlAsync($"UPDATE SecuenciaNumerica SET UltimoNumero = {contador}", Ct);

        (await EmitirAsync(Catalogos.SucursalId)).Errors.Single().Code.ShouldBe("DOC_NUMERACION_DESINCRONIZADA");
        (await GrabadosAsync()).ShouldBe("1-1,1-2");
        (await ContadorAsync()).ShouldBe(contador);

        // Volver el contador al último emitido alcanza para seguir.
        await Api.EjecutarSqlAsync("UPDATE SecuenciaNumerica SET UltimoNumero = 2", Ct);
        (await NumeroAsync(Catalogos.SucursalId)).ShouldBe("0001-3");
    }

    [Fact]
    public async Task Con_el_contador_cargado_a_mano_antes_de_emitir_sigue_desde_ese_numero()
    {
        await AsignarAsync(await CrearPuntoAsync(1), Catalogos.SucursalId);
        // La misma receta que está en Documentacion/API/Modulos/Documentos.md.
        await Api.EjecutarSqlAsync("""
            INSERT INTO SecuenciaNumerica (ObjetoId, TipoComprobanteId, PuntoVenta, UltimoNumero, CreateUserId)
            SELECT o.Id, t.Id, 1, 1500, 1
            FROM SecuenciaObjeto o CROSS JOIN TipoComprobante t
            WHERE o.Codigo = 'COMPROBANTE' AND t.Codigo = 'FACTB';
            """, Ct);

        (await NumeroAsync(Catalogos.SucursalId)).ShouldBe("0001-1501");
        (await NumeroAsync(Catalogos.SucursalId)).ShouldBe("0001-1502");
        (await NumeroAsync(Catalogos.SucursalId, _facturaA)).ShouldBe("0001-1");
    }

    [Fact]
    public async Task La_fecha_no_vuelve_atras_dentro_del_mismo_tipo_y_no_consume_el_numero()
    {
        await AsignarAsync(await CrearPuntoAsync(1), Catalogos.SucursalId);
        await NumeroAsync(Catalogos.SucursalId);

        (await EmitirAsync(Catalogos.SucursalId, fecha: Hoy.AddDays(-1))).Errors.Single().Code.ShouldBe("DOC_FECHA_ANTERIOR");

        (await GrabadosAsync()).ShouldBe("1-1");
        (await NumeroAsync(Catalogos.SucursalId, _facturaA, Hoy.AddDays(-1))).ShouldBe("0001-1");
        (await NumeroAsync(Catalogos.SucursalId, fecha: Hoy)).ShouldBe("0001-2");
        (await NumeroAsync(Catalogos.SucursalId, fecha: Hoy.AddDays(1))).ShouldBe("0001-3");
    }

    [Fact]
    public async Task Con_fecha_futura_no_se_emite_y_la_serie_no_queda_trabada()
    {
        await AsignarAsync(await CrearPuntoAsync(1), Catalogos.SucursalId);
        var hoy = DateOnly.FromDateTime(Api.Servicios.GetRequiredService<TimeProvider>().GetLocalNow().DateTime);

        (await EmitirAsync(Catalogos.SucursalId, fecha: hoy.AddDays(2))).Errors.Single().Code.ShouldBe("DOC_FECHA_FUTURA");

        (await GrabadosAsync()).ShouldBeEmpty();
        (await NumeroAsync(Catalogos.SucursalId, fecha: hoy)).ShouldBe("0001-1");
    }

    [Fact]
    public async Task Fuera_de_una_transaccion_no_se_puede_tomar_un_numero()
    {
        await AsignarAsync(await CrearPuntoAsync(1), Catalogos.SucursalId);
        await NumeroAsync(Catalogos.SucursalId);
        await using var scope = Api.Servicios.CreateAsyncScope();
        var emisor = scope.ServiceProvider.GetRequiredService<EmisorDocumentos>();

        await Should.ThrowAsync<InvalidOperationException>(() => emisor.EmitirAsync(Emision(Catalogos.SucursalId), Ct));

        (await ContadorAsync()).ShouldBe(1);
        (await GrabadosAsync()).ShouldBe("1-1");
    }

    [Fact]
    public async Task Cambiar_el_numero_del_punto_de_venta_espera_a_la_primera_emision_en_curso_y_se_rechaza()
    {
        var (una, _, punto) = await DosSucursalesAsync();
        var version = await VersionAsync("PuntoVenta", punto);
        using var enCurso = new EmisionDetenida();

        var emision = EmitirAsync(una, antesDeTerminar: enCurso.DetenerAsync);
        await enCurso.Grabada.WaitAsync(TimeSpan.FromSeconds(10), Ct);
        var cambio = Api.PutAsync($"MIGASOFT/puntos-venta/{punto}",
            new { rowVersion = version, numero = 5, descripcion = "Otro", activo = true }, Ct);
        (await Task.WhenAny(cambio, Task.Delay(TimeSpan.FromSeconds(1), Ct))).ShouldNotBe(cambio);
        enCurso.Seguir(null);

        (await emision.WaitAsync(TimeSpan.FromSeconds(10), Ct)).IsSuccess.ShouldBeTrue();
        (await cambio.WaitAsync(TimeSpan.FromSeconds(10), Ct)).Debe(HttpStatusCode.UnprocessableEntity, "CAT_PUNTO_VENTA_NUMERO_USADO");
        (await Api.EscalarAsync<short>($"SELECT Numero FROM PuntoVenta WHERE Id = {punto}", Ct)).ShouldBe((short)1);
    }

    /// <summary>
    /// Frena una emisión con el documento grabado y sin confirmar, hasta que el test la deja seguir. Si el test falla
    /// antes, el using la deshace: si quedara abierta, sus bloqueos trabarían la limpieza de los tests que siguen.
    /// </summary>
    private sealed class EmisionDetenida : IDisposable
    {
        private readonly TaskCompletionSource _grabada = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<AppError?> _seguir = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Grabada => _grabada.Task;

        public Task<AppError?> DetenerAsync()
        {
            _grabada.SetResult();
            return _seguir.Task;
        }

        public void Seguir(AppError? error) => _seguir.SetResult(error);

        public void Dispose() => _seguir.TrySetResult(ErrorPosterior);
    }
}
