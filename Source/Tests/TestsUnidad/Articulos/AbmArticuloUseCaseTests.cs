using BizArticulos.Commands;
using BizArticulos.Entities;
using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizArticulos.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using NSubstitute;
using static TestsUnidad.Articulos.DatosArticuloPrueba;

namespace TestsUnidad.Articulos;

/// <summary>
/// Ramas del alta, la modificación y la baja de artículos: usuario, versión, errores acumulados, qué referencias se
/// validan, y cuándo importan el stock y los movimientos.
/// </summary>
public class AbmArticuloUseCaseTests
{
    private const int Usuario = 7;
    private const int ArticuloId = 5;
    private static readonly byte[] Version = [1, 2, 3];

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IArticuloRepository _articulos = Substitute.For<IArticuloRepository>();
    private readonly IReferenciasArticulo _referencias = Substitute.For<IReferenciasArticulo>();
    private readonly AddArticuloUseCase _alta;
    private readonly UpdateArticuloUseCase _modificacion;
    private readonly DeleteArticuloUseCase _baja;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public AbmArticuloUseCaseTests()
    {
        _alta = new AddArticuloUseCase(_articulos, _referencias);
        _modificacion = new UpdateArticuloUseCase(_unitOfWork, _articulos, _referencias);
        _baja = new DeleteArticuloUseCase(_unitOfWork, _articulos, _referencias);

        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>())
            .Returns(llamada => llamada.Arg<Func<CancellationToken, Task<Result>>>()(llamada.Arg<CancellationToken>()));
        _articulos.AddAsync(Arg.Any<int>(), Arg.Any<Articulo>(), Arg.Any<IReadOnlyList<ArticuloCodigo>>(), Arg.Any<CancellationToken>())
            .Returns(Result<int>.Success(ArticuloId));
        _articulos.UpdateAsync(Arg.Any<int>(), Arg.Any<Articulo>(), Arg.Any<IReadOnlyList<ArticuloCodigo>>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _articulos.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _articulos.GetDetalleAsync(ArticuloId, Arg.Any<CancellationToken>())
            .Returns(Result<ArticuloDetalle>.Success(Detalle(ArticuloId, codigoIds: 10)));
        _articulos.ExisteAsync(ArticuloId, Arg.Any<CancellationToken>()).Returns(true);
        _referencias.BuscarCodigosEnUsoAsync(Arg.Any<IReadOnlyList<string>>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns([]);
        _referencias.BuscarInexistentesAsync(Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns([]);
    }

    private static ModificacionArticuloCommand Modificacion(DatosArticulo datos, byte[]? version = null) =>
        new(Usuario, ArticuloId, version ?? Version, datos);

    private static IReadOnlyList<string> Codigos(Result resultado) => [.. resultado.Errors.Select(e => e.Code)];

    [Fact]
    public async Task Alta_busca_duplicados_ya_normalizados_y_guarda_con_el_usuario_que_crea()
    {
        var resultado = await _alta.ExecuteAsync(new AltaArticuloCommand(Usuario, Datos(codigo: " PAN01 ", codigos: Codigo(" 7790001 "))), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        await _referencias.Received(1).ExisteCodigoAsync("PAN01", null, Arg.Any<CancellationToken>());
        await _referencias.Received(1).BuscarCodigosEnUsoAsync(
            Arg.Is<IReadOnlyList<string>>(c => c.SequenceEqual(new[] { "7790001" })), null, Arg.Any<CancellationToken>());
        await _articulos.Received(1).AddAsync(Usuario, Arg.Is<Articulo>(a => a.Codigo == "PAN01"),
            Arg.Is<IReadOnlyList<ArticuloCodigo>>(c => c.Single().Codigo == "7790001"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Alta_acumula_todos_los_errores_y_no_guarda()
    {
        _referencias.ExisteCodigoAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>()).Returns(true);
        _referencias.BuscarCodigosEnUsoAsync(Arg.Any<IReadOnlyList<string>>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(["7790001"]);
        _referencias.BuscarInexistentesAsync(Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns([new ReferenciaInexistente("la unidad de medida", "2")]);

        var resultado = await _alta.ExecuteAsync(
            new AltaArticuloCommand(Usuario, Datos(tipo: "S", controlaStock: true, codigos: Codigo("7790001"))), _ct);

        Codigos(resultado).ShouldBe([
            "ART_SERVICIO_CONTROLA_STOCK", "ART_CODIGO_DUPLICADO", "ART_CODIGO_BARRAS_DUPLICADO", "ART_REFERENCIA_INEXISTENTE"]);
        await _articulos.DidNotReceive().AddAsync(Arg.Any<int>(), Arg.Any<Articulo>(), Arg.Any<IReadOnlyList<ArticuloCodigo>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Alta_sin_usuario_no_consulta_nada() =>
        Codigos(await _alta.ExecuteAsync(new AltaArticuloCommand(0, Datos()), _ct)).ShouldBe(["GEN_USUARIO_REQUERIDO"]);

    [Fact]
    public async Task Modificacion_solo_valida_las_referencias_que_cambiaron()
    {
        await _modificacion.ExecuteAsync(Modificacion(Datos(unidad: UnidadKg, alicuota: 99)), _ct);

        // Tipo y unidad son los mismos que tiene el artículo: van en null. La alícuota cambió.
        await _referencias.Received(1).BuscarInexistentesAsync(null, null, 99, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Modificacion_excluye_al_propio_articulo_al_buscar_duplicados()
    {
        await _modificacion.ExecuteAsync(Modificacion(Datos(codigos: Codigo("7790010", id: 10))), _ct);

        await _referencias.Received(1).ExisteCodigoAsync("PAN01", ArticuloId, Arg.Any<CancellationToken>());
        await _referencias.Received(1).BuscarCodigosEnUsoAsync(Arg.Any<IReadOnlyList<string>>(), ArticuloId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Cambiar_la_unidad_de_un_articulo_con_movimientos_se_rechaza()
    {
        _referencias.TieneMovimientosAsync(ArticuloId, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _modificacion.ExecuteAsync(Modificacion(Datos(unidad: 3)), _ct);

        Codigos(resultado).ShouldBe(["ART_UNIDAD_CON_MOVIMIENTOS"]);
        await _articulos.DidNotReceive().UpdateAsync(Arg.Any<int>(), Arg.Any<Articulo>(), Arg.Any<IReadOnlyList<ArticuloCodigo>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sin_cambiar_la_unidad_los_movimientos_no_importan()
    {
        _referencias.TieneMovimientosAsync(ArticuloId, Arg.Any<CancellationToken>()).Returns(true);

        (await _modificacion.ExecuteAsync(Modificacion(Datos(unidad: UnidadKg)), _ct)).IsSuccess.ShouldBeTrue();
        await _referencias.DidNotReceive().TieneMovimientosAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Dejar_de_controlar_stock_con_stock_se_rechaza()
    {
        _referencias.TieneStockAsync(ArticuloId, Arg.Any<CancellationToken>()).Returns(true);

        Codigos(await _modificacion.ExecuteAsync(Modificacion(Datos(controlaStock: false)), _ct))
            .ShouldBe(["ART_CONTROL_STOCK_CON_STOCK"]);
    }

    [Fact]
    public async Task Si_ya_no_controlaba_stock_el_stock_no_se_consulta()
    {
        _articulos.GetDetalleAsync(ArticuloId, Arg.Any<CancellationToken>())
            .Returns(Result<ArticuloDetalle>.Success(Detalle(ArticuloId, controlaStock: false)));

        (await _modificacion.ExecuteAsync(Modificacion(Datos(controlaStock: false)), _ct)).IsSuccess.ShouldBeTrue();
        await _referencias.DidNotReceive().TieneStockAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Modificacion_guarda_en_una_transaccion_con_la_version_de_la_UI()
    {
        (await _modificacion.ExecuteAsync(Modificacion(Datos()), _ct)).IsSuccess.ShouldBeTrue();

        await _unitOfWork.Received(1).ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>());
        await _articulos.Received(1).UpdateAsync(Usuario, Arg.Is<Articulo>(a => a.Id == ArticuloId && a.RowVersion == Version),
            Arg.Any<IReadOnlyList<ArticuloCodigo>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Modificacion_sin_version_no_lee_el_articulo()
    {
        Codigos(await _modificacion.ExecuteAsync(Modificacion(Datos(), version: []), _ct)).ShouldBe(["GEN_VERSION_REQUERIDA"]);
        await _articulos.DidNotReceive().GetDetalleAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Modificacion_de_un_articulo_inexistente_devuelve_404_sin_guardar()
    {
        _articulos.GetDetalleAsync(ArticuloId, Arg.Any<CancellationToken>())
            .Returns(Result<ArticuloDetalle>.Failure(Errors.Articulos.NoEncontrado));

        Codigos(await _modificacion.ExecuteAsync(Modificacion(Datos()), _ct)).ShouldBe(["ART_NO_ENCONTRADO"]);
        await _articulos.DidNotReceive().UpdateAsync(Arg.Any<int>(), Arg.Any<Articulo>(), Arg.Any<IReadOnlyList<ArticuloCodigo>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Baja_con_stock_se_rechaza_sin_dar_de_baja()
    {
        _referencias.TieneStockAsync(ArticuloId, Arg.Any<CancellationToken>()).Returns(true);

        Codigos(await _baja.ExecuteAsync(new BajaArticuloCommand(Usuario, ArticuloId, Version), _ct)).ShouldBe(["ART_CON_STOCK"]);
        await _articulos.DidNotReceive().SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Baja_sin_stock_da_de_baja_en_una_transaccion()
    {
        (await _baja.ExecuteAsync(new BajaArticuloCommand(Usuario, ArticuloId, Version), _ct)).IsSuccess.ShouldBeTrue();

        await _unitOfWork.Received(1).ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>());
        await _articulos.Received(1).SoftDeleteAsync(Usuario, ArticuloId, Version, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0, true, "GEN_USUARIO_REQUERIDO")]
    [InlineData(Usuario, false, "GEN_VERSION_REQUERIDA")]
    public async Task Baja_sin_usuario_o_sin_version_no_consulta_nada(int usuario, bool conVersion, string codigo)
    {
        Codigos(await _baja.ExecuteAsync(new BajaArticuloCommand(usuario, ArticuloId, conVersion ? Version : []), _ct))
            .ShouldBe([codigo]);
        await _articulos.DidNotReceive().ExisteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Baja_de_un_articulo_inexistente_devuelve_404()
    {
        _articulos.ExisteAsync(ArticuloId, Arg.Any<CancellationToken>()).Returns(false);

        Codigos(await _baja.ExecuteAsync(new BajaArticuloCommand(Usuario, ArticuloId, Version), _ct)).ShouldBe(["ART_NO_ENCONTRADO"]);
    }

    [Theory]
    [InlineData(null, "G")]
    [InlineData("e", "E")]
    [InlineData("N", "N")]
    public async Task Alta_guarda_el_tratamiento_de_IVA_en_mayuscula_y_sin_el_es_gravado(string? tratamiento, string guardado)
    {
        _referencias.GetPorcentajeAlicuotaAsync(AlicuotaGeneral, Arg.Any<CancellationToken>()).Returns(guardado == "G" ? 21m : 0m);

        (await _alta.ExecuteAsync(new AltaArticuloCommand(Usuario, Datos() with { TratamientoIVA = tratamiento }), _ct)).IsSuccess.ShouldBeTrue();

        await _articulos.Received(1).AddAsync(Usuario, Arg.Is<Articulo>(a => a.TratamientoIVA == guardado),
            Arg.Any<IReadOnlyList<ArticuloCodigo>>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("E")]
    [InlineData("N")]
    public async Task Un_articulo_sin_IVA_con_alicuota_se_rechaza_en_el_alta_y_en_la_modificacion(string tratamiento)
    {
        _referencias.GetPorcentajeAlicuotaAsync(AlicuotaGeneral, Arg.Any<CancellationToken>()).Returns(21m);
        var datos = Datos() with { TratamientoIVA = tratamiento };

        Codigos(await _alta.ExecuteAsync(new AltaArticuloCommand(Usuario, datos), _ct)).ShouldBe(["ART_SIN_IVA_CON_ALICUOTA"]);
        Codigos(await _modificacion.ExecuteAsync(Modificacion(datos), _ct)).ShouldBe(["ART_SIN_IVA_CON_ALICUOTA"]);
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Modificar_sin_mandar_el_tratamiento_conserva_el_que_tenia()
    {
        var actual = Detalle(ArticuloId);
        var exento = new Articulo
        {
            Id = ArticuloId, Codigo = "PAN01", Descripcion = "Pan francés", ArticuloTipoId = "P", UnidadMedidaId = UnidadKg,
            ControlaStock = true, AlicuotaIVAId = AlicuotaGeneral, TratamientoIVA = "E", Activo = true
        };
        _articulos.GetDetalleAsync(ArticuloId, Arg.Any<CancellationToken>())
            .Returns(Result<ArticuloDetalle>.Success(actual with { Articulo = exento }));
        _referencias.GetPorcentajeAlicuotaAsync(AlicuotaGeneral, Arg.Any<CancellationToken>()).Returns(0m);

        (await _modificacion.ExecuteAsync(Modificacion(Datos()), _ct)).IsSuccess.ShouldBeTrue();
        await _articulos.Received(1).UpdateAsync(Usuario, Arg.Is<Articulo>(a => a.TratamientoIVA == "E"),
            Arg.Any<IReadOnlyList<ArticuloCodigo>>(), Arg.Any<CancellationToken>());

        // Y si le ponen IVA sin decir el tratamiento, sigue siendo exento: se rechaza.
        _referencias.GetPorcentajeAlicuotaAsync(AlicuotaGeneral, Arg.Any<CancellationToken>()).Returns(21m);
        Codigos(await _modificacion.ExecuteAsync(Modificacion(Datos()), _ct)).ShouldBe(["ART_SIN_IVA_CON_ALICUOTA"]);
    }
}
