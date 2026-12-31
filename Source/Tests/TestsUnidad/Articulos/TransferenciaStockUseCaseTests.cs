using BizArticulos.Commands;
using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizArticulos.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using BizDocumentos.Entities;
using BizDocumentos.Interfaces;
using BizDocumentos.QueryResults;
using BizDocumentos.UseCases;
using NSubstitute;
using TestsUnidad.Core;

namespace TestsUnidad.Articulos;

/// <summary>
/// Ramas de la transferencia: los dos documentos enlazados, el orden de bloqueo de las patas, las validaciones
/// acumuladas y los fallos dentro de la transacción.
/// </summary>
public class TransferenciaStockUseCaseTests
{
    private const int Usuario = 7;
    private const int Origen = 5;
    private const int Destino = 3;
    private const int TipoTrs = 31;
    private const int TipoTre = 32;
    private const int SalidaId = 900;
    private const int EntradaId = 901;
    private static readonly DateTimeOffset Ahora = new(2026, 12, 5, 18, 30, 0, TimeSpan.Zero);

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IReferenciasMovimientoStock _referencias = Substitute.For<IReferenciasMovimientoStock>();
    private readonly IMovimientoStockRepository _movimientos = Substitute.For<IMovimientoStockRepository>();
    private readonly IDocumentoRepository _documentos = Substitute.For<IDocumentoRepository>();
    private readonly IStockRepository _stock = Substitute.For<IStockRepository>();
    private readonly AddTransferenciaStockUseCase _transferencia;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public TransferenciaStockUseCaseTests()
    {
        _transferencia = new AddTransferenciaStockUseCase(_unitOfWork, _referencias, _movimientos,
            new EmisorDocumentos(_documentos, new RelojFijo(Ahora)), new RegistradorStock(_stock), new RelojFijo(Ahora));

        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result<(int, int)>>>>(), Arg.Any<CancellationToken>())
            .Returns(llamada => llamada.Arg<Func<CancellationToken, Task<Result<(int, int)>>>>()(llamada.Arg<CancellationToken>()));
        _referencias.GetTipoPorCodigoAsync("TRS", Arg.Any<CancellationToken>())
            .Returns(new TipoMovimientoStock(TipoTrs, "TRS", "Transferencia salida", "R", "TRANSFERENCIAS_STOCK"));
        _referencias.GetTipoPorCodigoAsync("TRE", Arg.Any<CancellationToken>())
            .Returns(new TipoMovimientoStock(TipoTre, "TRE", "Transferencia entrada", "S", "TRANSFERENCIAS_STOCK"));
        _referencias.ExisteSucursalAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(true);
        _referencias.GetArticulosAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns([new ArticuloMovible(1, "PAN01", Activo: true, ControlaStock: true)]);

        _documentos.GetObjetoAsync("MOVIMIENTO_STOCK", Arg.Any<CancellationToken>())
            .Returns(new SecuenciaObjeto { Id = 2, Codigo = "MOVIMIENTO_STOCK", Descripcion = "Movimientos de stock" });
        _documentos.GetPrefijoSucursalAsync(Origen, Arg.Any<CancellationToken>()).Returns("0005");
        _documentos.GetPrefijoSucursalAsync(Destino, Arg.Any<CancellationToken>()).Returns("0003");
        _documentos.TomarNumeroAsync(Arg.Any<int>(), Arg.Any<SerieNumeracion>(), Arg.Any<CancellationToken>()).Returns(new NumeroTomado(40, 1));
        _documentos.InsertarAsync(Arg.Any<int>(), Arg.Is<Documento>(d => d.TipoComprobanteId == TipoTrs), Arg.Any<CancellationToken>())
            .Returns(SalidaId);
        _documentos.InsertarAsync(Arg.Any<int>(), Arg.Is<Documento>(d => d.TipoComprobanteId == TipoTre), Arg.Any<CancellationToken>())
            .Returns(EntradaId);
        _movimientos.GetDetalleAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(llamada => Detalle(llamada.Arg<int>()));
    }

    private static MovimientoStockDetalle Detalle(int id) =>
        new(id, 0, "", "", "", 0, "", "", 1, new DateOnly(2026, 12, 5), null, false, []);

    private static TransferenciaStockCommand Transferencia(int origen = Origen, int destino = Destino, params LineaStock[] lineas) =>
        new(Usuario, origen, destino, "Reposición", lineas.Length == 0 ? [new LineaStock(1, 4)] : lineas);

    private static IReadOnlyList<string> Codigos(Result resultado) => [.. resultado.Errors.Select(e => e.Code)];

    [Fact]
    public async Task Emite_la_salida_en_el_origen_y_la_entrada_en_el_destino_enlazada_a_la_salida()
    {
        var resultado = await _transferencia.ExecuteAsync(Transferencia(), _ct);

        resultado.Value!.Salida.Id.ShouldBe(SalidaId);
        resultado.Value.Entrada.Id.ShouldBe(EntradaId);
        await _documentos.Received(1).InsertarAsync(Usuario, Arg.Is<Documento>(d =>
            d.TipoComprobanteId == TipoTrs && d.SucursalId == Origen && d.Prefijo == "0005" && d.DocumentoOrigenId == null
            && d.Fecha == new DateOnly(2026, 12, 5) && d.Observaciones == "Reposición"), Arg.Any<CancellationToken>());
        await _documentos.Received(1).InsertarAsync(Usuario, Arg.Is<Documento>(d =>
            d.TipoComprobanteId == TipoTre && d.SucursalId == Destino && d.Prefijo == "0003" && d.DocumentoOrigenId == SalidaId
            && d.Fecha == new DateOnly(2026, 12, 5) && d.Observaciones == "Reposición"), Arg.Any<CancellationToken>());
        await _stock.Received(1).RegistrarAsync(Usuario, Arg.Is<MovimientoStock>(m =>
            m.DocumentoId == SalidaId && m.SucursalId == Origen && m.Impacto == "R" && m.FechaMovimiento == Ahora.DateTime
            && m.Lineas.Single() == new LineaStock(1, 4)), Arg.Any<CancellationToken>());
        await _stock.Received(1).RegistrarAsync(Usuario, Arg.Is<MovimientoStock>(m =>
            m.DocumentoId == EntradaId && m.SucursalId == Destino && m.Impacto == "S" && m.FechaMovimiento == Ahora.DateTime
            && m.Lineas.Single() == new LineaStock(1, 4)), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(Origen, Destino)]
    [InlineData(Destino, Origen)]
    public async Task Mueve_el_stock_de_la_sucursal_de_Id_menor_primero_sin_importar_cual_es_el_origen(int origen, int destino)
    {
        await _transferencia.ExecuteAsync(Transferencia(origen, destino), _ct);

        Received.InOrder(() =>
        {
            _stock.RegistrarAsync(Usuario, Arg.Is<MovimientoStock>(m => m.SucursalId == Destino), Arg.Any<CancellationToken>());
            _stock.RegistrarAsync(Usuario, Arg.Is<MovimientoStock>(m => m.SucursalId == Origen), Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Sin_stock_en_el_origen_devuelve_el_error_del_articulo_y_no_lee_los_detalles()
    {
        _stock.RegistrarAsync(Arg.Any<int>(), Arg.Is<MovimientoStock>(m => m.Impacto == "R"), Arg.Any<CancellationToken>())
            .Returns(new ArticuloSinStock(1, "PAN01", "Pan francés"));

        var resultado = await _transferencia.ExecuteAsync(Transferencia(), _ct);

        Codigos(resultado).ShouldBe(["ART_STOCK_INSUFICIENTE"]);
        await _movimientos.DidNotReceive().GetDetalleAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_el_numero_de_la_entrada_ya_esta_usado_no_mueve_stock_y_devuelve_el_conflicto()
    {
        _documentos.InsertarAsync(Arg.Any<int>(), Arg.Is<Documento>(d => d.TipoComprobanteId == TipoTre), Arg.Any<CancellationToken>())
            .Returns((int?)null);

        var resultado = await _transferencia.ExecuteAsync(Transferencia(), _ct);

        Codigos(resultado).ShouldBe(["DOC_NUMERO_EN_USO"]);
        await _stock.DidNotReceive().RegistrarAsync(Arg.Any<int>(), Arg.Any<MovimientoStock>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Acumula_misma_sucursal_y_errores_de_articulos_y_no_abre_la_transaccion()
    {
        _referencias.GetArticulosAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns([new ArticuloMovible(2, "SRV", Activo: true, ControlaStock: false)]);

        var resultado = await _transferencia.ExecuteAsync(
            Transferencia(Origen, Origen, new LineaStock(1, 1), new LineaStock(2, 1), new LineaStock(1, 2)), _ct);

        Codigos(resultado).ShouldBe([
            "ART_ARTICULO_REPETIDO", "ART_TRANSFERENCIA_MISMA_SUCURSAL", "ART_REFERENCIA_INEXISTENTE", "ART_NO_CONTROLA_STOCK"]);
        await _unitOfWork.DidNotReceive().ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task<Result<(int, int)>>>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Avisa_cual_sucursal_no_existe()
    {
        _referencias.ExisteSucursalAsync(Origen, Arg.Any<CancellationToken>()).Returns(false);
        _referencias.ExisteSucursalAsync(Destino, Arg.Any<CancellationToken>()).Returns(false);

        var resultado = await _transferencia.ExecuteAsync(Transferencia(), _ct);

        resultado.Errors.Select(e => e.Message).ShouldBe([
            $"No existe la sucursal de origen con id {Origen}.", $"No existe la sucursal de destino con id {Destino}."]);
    }

    [Fact]
    public async Task Sin_usuario_no_consulta_nada()
    {
        Codigos(await _transferencia.ExecuteAsync(Transferencia() with { UserId = 0 }, _ct)).ShouldBe(["GEN_USUARIO_REQUERIDO"]);
        await _referencias.DidNotReceive().ExisteSucursalAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("AJUSTES_STOCK", "R")]
    [InlineData("TRANSFERENCIAS_STOCK", "S")]
    public async Task Un_tipo_de_transferencia_mal_sembrado_es_un_error_de_configuracion(string grupo, string impacto)
    {
        _referencias.GetTipoPorCodigoAsync("TRS", Arg.Any<CancellationToken>())
            .Returns(new TipoMovimientoStock(TipoTrs, "TRS", "Transferencia salida", impacto, grupo));

        await Should.ThrowAsync<InvalidOperationException>(() => _transferencia.ExecuteAsync(Transferencia(), _ct));
        await _unitOfWork.DidNotReceive().ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task<Result<(int, int)>>>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sin_el_tipo_sembrado_es_un_error_de_configuracion()
    {
        _referencias.GetTipoPorCodigoAsync("TRE", Arg.Any<CancellationToken>()).Returns((TipoMovimientoStock?)null);

        await Should.ThrowAsync<InvalidOperationException>(() => _transferencia.ExecuteAsync(Transferencia(), _ct));
    }
}
