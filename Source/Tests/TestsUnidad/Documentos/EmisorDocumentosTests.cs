using BizDocumentos.Commands;
using BizDocumentos.Entities;
using BizDocumentos.Interfaces;
using BizDocumentos.QueryResults;
using BizDocumentos.UseCases;
using NSubstitute;

namespace TestsUnidad.Documentos;

/// <summary>El emisor arma la serie con el prefijo de la sucursal y el año (si el objeto corta por año) y numera el documento.</summary>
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
        _emisor = new EmisorDocumentos(_repositorio);
        _repositorio.GetPrefijoSucursalAsync(Sucursal, Arg.Any<CancellationToken>()).Returns("0003");
        _repositorio.TomarNumeroAsync(Arg.Any<int>(), Arg.Any<SerieInterna>(), Arg.Any<CancellationToken>())
            .Returns(new NumeroTomado(40, 15));
        _repositorio.InsertarAsync(Arg.Any<int>(), Arg.Any<Documento>(), Arg.Any<CancellationToken>()).Returns(900);
    }

    private void Objeto(bool cortaPorAnio = false, bool requierePuntoVenta = false) =>
        _repositorio.GetObjetoAsync("OBJ", Arg.Any<CancellationToken>()).Returns(new SecuenciaObjeto
        {
            Id = 2, Codigo = "OBJ", Descripcion = "Objeto", CortaPorAnio = cortaPorAnio, RequierePuntoVenta = requierePuntoVenta
        });

    private static EmisionDocumento Emision() =>
        new(Usuario, "OBJ", Tipo, Sucursal, new DateOnly(2026, 12, 5), "Cierre", DocumentoOrigenId: 77);

    [Fact]
    public async Task Numera_con_el_prefijo_de_la_sucursal_y_guarda_el_documento_con_ese_numero()
    {
        Objeto();

        var emitido = await _emisor.EmitirAsync(Emision(), _ct);

        emitido.Value.ShouldBe(new DocumentoEmitido(900, "0003", 15));
        await _repositorio.Received(1).TomarNumeroAsync(Usuario, new SerieInterna(2, Tipo, Sucursal, 0, "0003"), Arg.Any<CancellationToken>());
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

        await _repositorio.Received(1).TomarNumeroAsync(Usuario, new SerieInterna(2, Tipo, Sucursal, 2026, "0003"), Arg.Any<CancellationToken>());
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

    [Fact]
    public async Task La_numeracion_fiscal_todavia_no_se_emite()
    {
        Objeto(requierePuntoVenta: true);

        await Should.ThrowAsync<InvalidOperationException>(() => _emisor.EmitirAsync(Emision(), _ct));
        await _repositorio.DidNotReceive().TomarNumeroAsync(Arg.Any<int>(), Arg.Any<SerieInterna>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sin_el_objeto_sembrado_es_un_error_de_configuracion() =>
        await Should.ThrowAsync<InvalidOperationException>(() => _emisor.EmitirAsync(Emision(), _ct));
}
