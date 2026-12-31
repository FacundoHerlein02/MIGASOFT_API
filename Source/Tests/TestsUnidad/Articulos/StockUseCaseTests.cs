using BizArticulos.Commands;
using BizArticulos.Domain;
using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizArticulos.UseCases;
using BizCore.Interfaces;
using BizCore.Paginacion;
using BizCore.Results;
using BizDocumentos.Entities;
using BizDocumentos.Interfaces;
using BizDocumentos.QueryResults;
using BizDocumentos.UseCases;
using NSubstitute;
using TestsUnidad.Core;

namespace TestsUnidad.Articulos;

/// <summary>
/// Ramas del ajuste de stock (validaciones acumuladas, tipo de ajuste, transacción y fecha) y del registrador (stock
/// insuficiente), más las reglas de las líneas y de la consulta del kardex.
/// </summary>
public class StockUseCaseTests
{
    private const int Usuario = 7;
    private const int Sucursal = 3;
    private const int TipoAje = 21;
    private static readonly DateTimeOffset Ahora = new(2026, 12, 5, 18, 30, 0, TimeSpan.Zero);

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IReferenciasMovimientoStock _referencias = Substitute.For<IReferenciasMovimientoStock>();
    private readonly IMovimientoStockRepository _movimientos = Substitute.For<IMovimientoStockRepository>();
    private readonly IDocumentoRepository _documentos = Substitute.For<IDocumentoRepository>();
    private readonly IStockRepository _stock = Substitute.For<IStockRepository>();
    private readonly AddAjusteStockUseCase _ajuste;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public StockUseCaseTests()
    {
        _ajuste = new AddAjusteStockUseCase(_unitOfWork, _referencias, _movimientos,
            new EmisorDocumentos(_documentos, new RelojFijo(Ahora)), new RegistradorStock(_stock), new RelojFijo(Ahora));

        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result<int>>>>(), Arg.Any<CancellationToken>())
            .Returns(llamada => llamada.Arg<Func<CancellationToken, Task<Result<int>>>>()(llamada.Arg<CancellationToken>()));
        _referencias.GetTipoAsync(TipoAje, Arg.Any<CancellationToken>())
            .Returns(new TipoMovimientoStock(TipoAje, "AJE", "Ajuste de egreso", "R", "AJUSTES_STOCK"));
        _referencias.ExisteSucursalAsync(Sucursal, Arg.Any<CancellationToken>()).Returns(true);
        _referencias.GetArticulosAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns([new ArticuloMovible(1, "PAN01", Activo: true, ControlaStock: true)]);

        _documentos.GetObjetoAsync("MOVIMIENTO_STOCK", Arg.Any<CancellationToken>())
            .Returns(new SecuenciaObjeto { Id = 2, Codigo = "MOVIMIENTO_STOCK", Descripcion = "Movimientos de stock" });
        _documentos.GetPrefijoSucursalAsync(Sucursal, Arg.Any<CancellationToken>()).Returns("0003");
        _documentos.TomarNumeroAsync(Arg.Any<int>(), Arg.Any<SerieNumeracion>(), Arg.Any<CancellationToken>()).Returns(new NumeroTomado(40, 1));
        _documentos.InsertarAsync(Arg.Any<int>(), Arg.Any<Documento>(), Arg.Any<CancellationToken>()).Returns(900);
        _movimientos.GetDetalleAsync(900, Arg.Any<CancellationToken>()).Returns(new MovimientoStockDetalle(
            900, TipoAje, "AJE", "Ajuste de egreso", "R", Sucursal, "Central", "0003", 1, new DateOnly(2026, 12, 5), null, false, []));
    }

    private static AjusteStockCommand Ajuste(int tipo = TipoAje, params LineaStock[] lineas) =>
        new(Usuario, tipo, Sucursal, "Rotura", lineas.Length == 0 ? [new LineaStock(1, 2.5m)] : lineas);

    private static IReadOnlyList<string> Codigos(Result resultado) => [.. resultado.Errors.Select(e => e.Code)];

    [Fact]
    public async Task El_ajuste_emite_un_movimiento_de_stock_con_la_fecha_de_hoy_y_registra_con_el_impacto_del_tipo()
    {
        var resultado = await _ajuste.ExecuteAsync(Ajuste(), _ct);

        resultado.Value!.Id.ShouldBe(900);
        await _documentos.Received(1).InsertarAsync(Usuario, Arg.Is<Documento>(d =>
            d.TipoComprobanteId == TipoAje && d.Fecha == new DateOnly(2026, 12, 5) && d.Observaciones == "Rotura"), Arg.Any<CancellationToken>());
        await _stock.Received(1).RegistrarAsync(Usuario, Arg.Is<MovimientoStock>(m =>
            m.DocumentoId == 900 && m.SucursalId == Sucursal && m.Impacto == "R" && m.FechaMovimiento == Ahora.DateTime
            && m.Lineas.Single() == new LineaStock(1, 2.5m)), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sin_stock_devuelve_el_error_del_articulo_y_no_lee_el_detalle()
    {
        _stock.RegistrarAsync(Arg.Any<int>(), Arg.Any<MovimientoStock>(), Arg.Any<CancellationToken>())
            .Returns(new ArticuloSinStock(1, "PAN01", "Pan francés"));

        var resultado = await _ajuste.ExecuteAsync(Ajuste(), _ct);

        Codigos(resultado).ShouldBe(["ART_STOCK_INSUFICIENTE"]);
        resultado.Errors.Single().Message.ShouldContain("PAN01 - Pan francés");
        await _movimientos.DidNotReceive().GetDetalleAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_el_numero_ya_esta_usado_no_mueve_stock_y_devuelve_el_conflicto()
    {
        _documentos.InsertarAsync(Arg.Any<int>(), Arg.Any<Documento>(), Arg.Any<CancellationToken>()).Returns((int?)null);

        var resultado = await _ajuste.ExecuteAsync(Ajuste(), _ct);

        Codigos(resultado).ShouldBe(["DOC_NUMERO_EN_USO"]);
        await _stock.DidNotReceive().RegistrarAsync(Arg.Any<int>(), Arg.Any<MovimientoStock>(), Arg.Any<CancellationToken>());
        await _movimientos.DidNotReceive().GetDetalleAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("TRANSFERENCIAS_STOCK", "R")]
    [InlineData("AJUSTES_STOCK", null)]
    public async Task Un_tipo_que_no_es_un_ajuste_con_impacto_se_rechaza(string grupo, string? impacto)
    {
        _referencias.GetTipoAsync(TipoAje, Arg.Any<CancellationToken>())
            .Returns(new TipoMovimientoStock(TipoAje, "XXX", "Otro", impacto, grupo));

        Codigos(await _ajuste.ExecuteAsync(Ajuste(), _ct)).ShouldBe(["ART_TIPO_AJUSTE_INVALIDO"]);
    }

    [Fact]
    public async Task Un_tipo_inexistente_se_rechaza() =>
        Codigos(await _ajuste.ExecuteAsync(Ajuste(tipo: 999), _ct)).ShouldBe(["ART_TIPO_AJUSTE_INVALIDO"]);

    [Fact]
    public async Task Acumula_los_errores_de_sucursal_y_de_cada_articulo_y_no_abre_la_transaccion()
    {
        _referencias.ExisteSucursalAsync(Sucursal, Arg.Any<CancellationToken>()).Returns(false);
        _referencias.GetArticulosAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>()).Returns([
            new ArticuloMovible(2, "INA", Activo: false, ControlaStock: true),
            new ArticuloMovible(3, "SRV", Activo: true, ControlaStock: false)]);

        var resultado = await _ajuste.ExecuteAsync(
            Ajuste(lineas: [new LineaStock(1, 1), new LineaStock(2, 1), new LineaStock(3, 1), new LineaStock(1, 4)]), _ct);

        Codigos(resultado).ShouldBe([
            "ART_ARTICULO_REPETIDO", "ART_REFERENCIA_INEXISTENTE", "ART_REFERENCIA_INEXISTENTE",
            "ART_ARTICULO_INACTIVO", "ART_NO_CONTROLA_STOCK"]);
        await _unitOfWork.DidNotReceive().ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task<Result<int>>>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sin_usuario_no_consulta_nada()
    {
        Codigos(await _ajuste.ExecuteAsync(Ajuste() with { UserId = 0 }, _ct)).ShouldBe(["GEN_USUARIO_REQUERIDO"]);
        await _referencias.DidNotReceive().GetTipoAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Las_lineas_no_pueden_faltar() =>
        ReglasMovimientoStock.ValidarLineas([]).Errors.Select(e => e.Code).ShouldBe(["ART_MOVIMIENTO_SIN_LINEAS"]);

    [Theory]
    [InlineData("X")]
    [InlineData("")]
    public async Task El_registrador_rechaza_un_impacto_que_no_es_suma_ni_resta(string impacto) =>
        await Should.ThrowAsync<ArgumentException>(() => new RegistradorStock(_stock).RegistrarAsync(
            Usuario, new MovimientoStock(1, Sucursal, impacto, Ahora.DateTime, [new LineaStock(1, 1)]), _ct));

    [Fact]
    public async Task El_registrador_rechaza_cantidades_que_no_son_positivas() =>
        await Should.ThrowAsync<ArgumentException>(() => new RegistradorStock(_stock).RegistrarAsync(
            Usuario, new MovimientoStock(1, Sucursal, "S", Ahora.DateTime, [new LineaStock(1, 0)]), _ct));

    [Theory]
    [InlineData(0, 50, null, null)]
    [InlineData(1, 201, null, null)]
    [InlineData(1, 50, "2026-12-05", "2026-12-04")]
    public async Task El_kardex_rechaza_paginas_invalidas_y_rangos_invertidos(int pagina, int tamanio, string? desde, string? hasta)
    {
        var consultas = Substitute.For<IConsultasStockRepository>();
        var filtro = new FiltroKardex(null, null, desde is null ? null : DateOnly.Parse(desde),
            hasta is null ? null : DateOnly.Parse(hasta), null, pagina, tamanio);

        Codigos(await new GetKardexArticulosUseCase(consultas).ExecuteAsync(filtro, _ct)).ShouldBe(["GEN_PARAMETROS_INVALIDOS"]);
        await consultas.DidNotReceive().GetKardexAsync(Arg.Any<FiltroKardex>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task El_kardex_acepta_un_rango_de_un_solo_dia()
    {
        var consultas = Substitute.For<IConsultasStockRepository>();
        consultas.GetKardexAsync(Arg.Any<FiltroKardex>(), Arg.Any<CancellationToken>()).Returns(new Pagina<MovimientoKardex>([], 1, 50, 0));
        var dia = new DateOnly(2026, 12, 5);

        (await new GetKardexArticulosUseCase(consultas).ExecuteAsync(new FiltroKardex(null, null, dia, dia, null, 1, 50), _ct))
            .IsSuccess.ShouldBeTrue();
    }
}
