using BizCatalogos.Commands;
using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCatalogos.QueryResults;
using BizCatalogos.UseCases;
using BizCore.Results;
using NSubstitute;

namespace TestsUnidad.Catalogos;

/// <summary>Ramas del ABM de sucursales: datos únicos, prefijo fijo desde que numeró y baja solo sin stock.</summary>
public class SucursalUseCaseTests
{
    private const int Actor = 7;
    private const int SucursalId = 4;
    private const int PuntoActual = 6;
    private const int ConsumidorFinalActual = 30;
    private static readonly byte[] Version = [1, 2, 3];

    private readonly ISucursalRepository _sucursales = Substitute.For<ISucursalRepository>();
    private readonly AddSucursalUseCase _alta;
    private readonly UpdateSucursalUseCase _modificacion;
    private readonly DeleteSucursalUseCase _baja;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public SucursalUseCaseTests()
    {
        var validador = new ValidadorSucursal(_sucursales);
        _alta = new AddSucursalUseCase(_sucursales, validador);
        _modificacion = new UpdateSucursalUseCase(_sucursales, validador);
        _baja = new DeleteSucursalUseCase(_sucursales);

        _sucursales.GetByIdAsync(SucursalId, Arg.Any<CancellationToken>()).Returns(Result<Sucursal>.Success(
            new Sucursal { Id = SucursalId, Codigo = "S1", Descripcion = "Centro", Prefijo = "0001", PuntoVentaId = PuntoActual, ClienteConsumidorFinalId = ConsumidorFinalActual }));
        EnUso(false, false, false);
        _sucursales.AddAsync(Arg.Any<Sucursal>(), Arg.Any<CancellationToken>()).Returns(l => Result<Sucursal>.Success(l.Arg<Sucursal>()));
        _sucursales.UpdateAsync(Arg.Any<Sucursal>(), Arg.Any<CancellationToken>()).Returns(l => Result<Sucursal>.Success(l.Arg<Sucursal>()));
        _sucursales.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
    }

    private void EnUso(bool codigo, bool descripcion, bool prefijo) =>
        _sucursales.BuscarEnUsoAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(new DatosSucursalEnUso(codigo, descripcion, prefijo));

    [Fact]
    public async Task Alta_busca_repetidos_y_guarda_con_los_datos_ya_recortados()
    {
        (await _alta.ExecuteAsync(new AltaSucursalCommand(Actor, " N ", " Norte ", " 0002 ", null, null), _ct)).IsSuccess.ShouldBeTrue();

        await _sucursales.Received(1).BuscarEnUsoAsync("N", "Norte", "0002", null, Arg.Any<CancellationToken>());
        await _sucursales.Received(1).AddAsync(
            Arg.Is<Sucursal>(s => s.Codigo == "N" && s.Descripcion == "Norte" && s.Prefijo == "0002" && s.CreateUserId == Actor),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(true, false, false, "CAT_SUCURSAL_CODIGO_EN_USO")]
    [InlineData(false, true, false, "CAT_SUCURSAL_DESCRIPCION_EN_USO")]
    [InlineData(false, false, true, "CAT_SUCURSAL_PREFIJO_EN_USO")]
    public async Task Cada_dato_repetido_frena_el_alta_y_la_modificacion_con_su_error(bool codigo, bool descripcion, bool prefijo, string error)
    {
        EnUso(codigo, descripcion, prefijo);

        var alta = await _alta.ExecuteAsync(new AltaSucursalCommand(Actor, "N", "Norte", "0002", null, null), _ct);
        var modificacion = await _modificacion.ExecuteAsync(new ModificacionSucursalCommand(Actor, SucursalId, "N", "Norte", "0001", null, null, Version), _ct);

        alta.Errors.Single().Code.ShouldBe(error);
        modificacion.Errors.Single().Code.ShouldBe(error);
        await _sucursales.DidNotReceive().AddAsync(Arg.Any<Sucursal>(), Arg.Any<CancellationToken>());
        await _sucursales.DidNotReceive().UpdateAsync(Arg.Any<Sucursal>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("0001", true, true)]
    [InlineData("0009", false, true)]
    [InlineData("0009", true, false)]
    public async Task El_prefijo_solo_cambia_si_la_sucursal_no_numero_nada(string prefijo, bool numero, bool guarda)
    {
        _sucursales.TieneNumeracionAsync(SucursalId, Arg.Any<CancellationToken>()).Returns(numero);

        var resultado = await _modificacion.ExecuteAsync(new ModificacionSucursalCommand(Actor, SucursalId, "S1", "Centro", prefijo, null, null, Version), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(guarda ? [] : ["CAT_SUCURSAL_PREFIJO_USADO"]);
        await _sucursales.Received(guarda ? 1 : 0).UpdateAsync(
            Arg.Is<Sucursal>(s => s.Id == SucursalId && s.Prefijo == prefijo && s.UpdatedUserId == Actor && s.RowVersion == Version), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Solo_se_da_de_baja_sin_stock(bool conStock)
    {
        _sucursales.TieneStockAsync(SucursalId, Arg.Any<CancellationToken>()).Returns(conStock);

        var resultado = await _baja.ExecuteAsync(new BajaSucursalCommand(Actor, SucursalId, Version), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(conStock ? ["CAT_SUCURSAL_CON_STOCK"] : []);
        await _sucursales.Received(conStock ? 0 : 1).SoftDeleteAsync(Actor, SucursalId, Version, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(PuntoActual, true)]
    [InlineData(8, true)]
    [InlineData(9, false)]
    public async Task El_punto_de_venta_tiene_que_estar_vigente_solo_si_cambia(int? puntoVentaId, bool guarda)
    {
        _sucursales.ExistePuntoVentaAsync(8, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _modificacion.ExecuteAsync(
            new ModificacionSucursalCommand(Actor, SucursalId, "S1", "Centro", "0001", puntoVentaId, null, Version), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(guarda ? [] : ["CAT_REFERENCIA_INEXISTENTE"]);
        await _sucursales.Received(guarda ? 1 : 0).UpdateAsync(Arg.Is<Sucursal>(s => s.PuntoVentaId == puntoVentaId), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(ConsumidorFinalActual, true)]
    [InlineData(31, true)]
    [InlineData(32, false)]
    public async Task El_consumidor_final_tiene_que_ser_valido_solo_si_cambia(int? clienteId, bool guarda)
    {
        _sucursales.ExisteConsumidorFinalAsync(31, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _modificacion.ExecuteAsync(
            new ModificacionSucursalCommand(Actor, SucursalId, "S1", "Centro", "0001", null, clienteId, Version), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(guarda ? [] : ["CAT_REFERENCIA_INEXISTENTE"]);
        await _sucursales.Received(guarda ? 1 : 0).UpdateAsync(
            Arg.Is<Sucursal>(s => s.ClienteConsumidorFinalId == clienteId), Arg.Any<CancellationToken>());
    }
}
