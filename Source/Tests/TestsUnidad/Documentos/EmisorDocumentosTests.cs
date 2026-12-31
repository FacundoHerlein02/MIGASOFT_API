using BizDocumentos.Commands;
using BizDocumentos.Entities;
using BizDocumentos.Interfaces;
using BizDocumentos.QueryResults;
using BizDocumentos.UseCases;
using NSubstitute;
using TestsUnidad.Core;

namespace TestsUnidad.Documentos;

/// <summary>
/// El emisor arma la serie (interna, con el prefijo de la sucursal y el año si el objeto corta; fiscal, con su punto de
/// venta) y numera el documento. La fiscal, además, exige que el número y la fecha sigan a los del último emitido.
/// </summary>
public class EmisorDocumentosTests
{
    private const int Usuario = 7;
    private const int Sucursal = 3;
    private const int Tipo = 11;

    private readonly IDocumentoRepository _repositorio = Substitute.For<IDocumentoRepository>();
    private readonly EmisorDocumentos _emisor;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public EmisorDocumentosTests()
    {
        _emisor = new EmisorDocumentos(_repositorio, new RelojFijo(new DateTimeOffset(2026, 12, 5, 23, 59, 0, TimeSpan.Zero)));
        _repositorio.GetPrefijoSucursalAsync(Sucursal, Arg.Any<CancellationToken>()).Returns("0003");
        _repositorio.TomarNumeroAsync(Arg.Any<int>(), Arg.Any<SerieNumeracion>(), Arg.Any<CancellationToken>())
            .Returns(new NumeroTomado(40, 15));
        _repositorio.InsertarAsync(Arg.Any<int>(), Arg.Any<Documento>(), Arg.Any<CancellationToken>()).Returns(900);
    }

    private void Objeto(bool cortaPorAnio = false, bool requierePuntoVenta = false) =>
        _repositorio.GetObjetoAsync("OBJ", Arg.Any<CancellationToken>()).Returns(new SecuenciaObjeto
        {
            Id = 2, Codigo = "OBJ", Descripcion = "Objeto", CortaPorAnio = cortaPorAnio, RequierePuntoVenta = requierePuntoVenta
        });

    private static EmisionDocumento Emision(int dia = 5) =>
        new(Usuario, "OBJ", Tipo, Sucursal, new DateOnly(2026, 12, dia), "Cierre", DocumentoOrigenId: 77);

    [Fact]
    public async Task Numera_con_el_prefijo_de_la_sucursal_y_guarda_el_documento_con_ese_numero()
    {
        Objeto();

        var emitido = await _emisor.EmitirAsync(Emision(), _ct);

        emitido.Value.ShouldBe(new DocumentoEmitido(900, "0003", 15));
        await _repositorio.Received(1).TomarNumeroAsync(Usuario, SerieNumeracion.Interna(2, Tipo, Sucursal, 0, "0003"), Arg.Any<CancellationToken>());
        await _repositorio.Received(1).InsertarAsync(Usuario, Arg.Is<Documento>(d =>
            d.TipoComprobanteId == Tipo && d.SecuenciaNumericaId == 40 && d.SucursalId == Sucursal && d.Prefijo == "0003"
            && d.PuntoVenta == null && d.Anio == 0 && d.Numero == 15 && d.Fecha == new DateOnly(2026, 12, 5)
            && d.Observaciones == "Cierre" && d.DocumentoOrigenId == 77), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_el_objeto_corta_por_anio_la_serie_y_el_documento_llevan_el_anio_del_documento()
    {
        Objeto(cortaPorAnio: true);

        await _emisor.EmitirAsync(Emision(), _ct);

        await _repositorio.Received(1).TomarNumeroAsync(Usuario, SerieNumeracion.Interna(2, Tipo, Sucursal, 2026, "0003"), Arg.Any<CancellationToken>());
        await _repositorio.Received(1).InsertarAsync(Usuario, Arg.Is<Documento>(d => d.Anio == 2026), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_el_numero_ya_esta_usado_devuelve_el_conflicto_con_el_numero()
    {
        Objeto();
        _repositorio.InsertarAsync(Arg.Any<int>(), Arg.Any<Documento>(), Arg.Any<CancellationToken>()).Returns((int?)null);

        var emitido = await _emisor.EmitirAsync(Emision(), _ct);

        emitido.Errors.Single().Code.ShouldBe("DOC_NUMERO_EN_USO");
        emitido.Errors.Single().Message.ShouldContain("0003-15");
    }

    private void PuntoVenta(short numero, bool habilitado = true) =>
        _repositorio.GetPuntoVentaCompartidoAsync(Sucursal, Arg.Any<CancellationToken>()).Returns(new PuntoVentaSucursal(numero, habilitado));

    private void Ultimo(long numero, DateOnly fecha) =>
        _repositorio.GetUltimoFiscalAsync(Tipo, 7, Arg.Any<CancellationToken>()).Returns(new UltimoEmitido(numero, fecha));

    [Fact]
    public async Task La_fiscal_numera_con_el_punto_de_venta_sin_prefijo_ni_anio_aunque_el_objeto_corte()
    {
        Objeto(cortaPorAnio: true, requierePuntoVenta: true);
        PuntoVenta(7);

        var emitido = await _emisor.EmitirAsync(Emision(), _ct);

        emitido.Value.ShouldBe(new DocumentoEmitido(900, "0007", 15));
        await _repositorio.Received(1).TomarNumeroAsync(Usuario, SerieNumeracion.Fiscal(2, Tipo, 7), Arg.Any<CancellationToken>());
        await _repositorio.Received(1).InsertarAsync(Usuario, Arg.Is<Documento>(d =>
            d.SucursalId == Sucursal && d.PuntoVenta == 7 && d.Prefijo == null && d.Anio == 0 && d.Numero == 15), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false, "DOC_SUCURSAL_SIN_PUNTO_VENTA")]
    [InlineData(true, "DOC_PUNTO_VENTA_INACTIVO")]
    public async Task Sin_punto_de_venta_habilitado_no_toma_ningun_numero(bool asignado, string error)
    {
        Objeto(requierePuntoVenta: true);
        if (asignado)
            PuntoVenta(7, habilitado: false);

        (await _emisor.EmitirAsync(Emision(), _ct)).Errors.Single().Code.ShouldBe(error);

        await _repositorio.DidNotReceive().TomarNumeroAsync(Arg.Any<int>(), Arg.Any<SerieNumeracion>(), Arg.Any<CancellationToken>());
    }

    // Hoy es 05/12/2026. La regla es solo de la fiscal: la interna no cambia.
    [Theory]
    [InlineData(true, 5, null)]
    [InlineData(true, 6, "DOC_FECHA_FUTURA")]
    [InlineData(false, 6, null)]
    public async Task La_fiscal_no_acepta_una_fecha_futura_ni_toma_el_numero(bool fiscal, int dia, string? error)
    {
        Objeto(requierePuntoVenta: fiscal);
        PuntoVenta(7);

        var emitido = await _emisor.EmitirAsync(Emision(dia), _ct);

        emitido.Errors.Select(e => e.Code).ShouldBe(error is null ? [] : [error]);
        await _repositorio.Received(error is null ? 1 : 0).TomarNumeroAsync(Arg.Any<int>(), Arg.Any<SerieNumeracion>(), Arg.Any<CancellationToken>());
    }

    // El número tomado es el 15, con fecha 05/12/2026.
    [Theory]
    [InlineData(14, "2026-12-05", null)]
    [InlineData(14, "2026-12-04", null)]
    [InlineData(14, "2026-12-06", "DOC_FECHA_ANTERIOR")]
    [InlineData(13, "2026-12-05", "DOC_NUMERACION_DESINCRONIZADA")]
    [InlineData(15, "2026-12-05", "DOC_NUMERACION_DESINCRONIZADA")]
    [InlineData(20, "2026-12-05", "DOC_NUMERACION_DESINCRONIZADA")]
    public async Task La_fiscal_solo_graba_el_numero_siguiente_al_ultimo_y_sin_volver_la_fecha_atras(long ultimo, string fecha, string? error)
    {
        Objeto(requierePuntoVenta: true);
        PuntoVenta(7);
        Ultimo(ultimo, DateOnly.Parse(fecha, System.Globalization.CultureInfo.InvariantCulture));

        var emitido = await _emisor.EmitirAsync(Emision(), _ct);

        emitido.Errors.Select(e => e.Code).ShouldBe(error is null ? [] : [error]);
        await _repositorio.Received(error is null ? 1 : 0).InsertarAsync(Arg.Any<int>(), Arg.Any<Documento>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sin_el_objeto_sembrado_es_un_error_de_configuracion() =>
        await Should.ThrowAsync<InvalidOperationException>(() => _emisor.EmitirAsync(Emision(), _ct));
}
