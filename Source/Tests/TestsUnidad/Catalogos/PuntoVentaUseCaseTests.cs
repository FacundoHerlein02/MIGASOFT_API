using BizCatalogos.Commands;
using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCatalogos.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using NSubstitute;

namespace TestsUnidad.Catalogos;

/// <summary>Ramas del ABM de puntos de venta: número único y fijo desde que numeró, y baja solo si ninguna sucursal lo usa.</summary>
public class PuntoVentaUseCaseTests
{
    private const int Actor = 7;
    private const int PuntoId = 4;
    private static readonly byte[] Version = [1, 2, 3];

    private readonly IPuntoVentaRepository _puntos = Substitute.For<IPuntoVentaRepository>();
    private readonly IUnitOfWork _unidad = Substitute.For<IUnitOfWork>();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public PuntoVentaUseCaseTests()
    {
        var actual = Result<PuntoVenta>.Success(new PuntoVenta { Id = PuntoId, Numero = 1, Descripcion = "Mostrador", Activo = true });
        _puntos.GetByIdAsync(PuntoId, Arg.Any<CancellationToken>()).Returns(actual);
        _puntos.GetByIdBloqueadoAsync(PuntoId, Arg.Any<CancellationToken>()).Returns(actual);
        _puntos.AddAsync(Arg.Any<PuntoVenta>(), Arg.Any<CancellationToken>()).Returns(l => Result<PuntoVenta>.Success(l.Arg<PuntoVenta>()));
        _puntos.UpdateAsync(Arg.Any<PuntoVenta>(), Arg.Any<CancellationToken>()).Returns(l => Result<PuntoVenta>.Success(l.Arg<PuntoVenta>()));
        _puntos.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
        _unidad.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result<PuntoVenta>>>>(), Arg.Any<CancellationToken>())
            .Returns(l => l.Arg<Func<CancellationToken, Task<Result<PuntoVenta>>>>()(l.Arg<CancellationToken>()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Alta_guarda_activo_y_recortado_solo_si_el_numero_esta_libre(bool enUso)
    {
        _puntos.ExisteNumeroAsync(2, null, Arg.Any<CancellationToken>()).Returns(enUso);

        var resultado = await new AddPuntoVentaUseCase(_puntos).ExecuteAsync(new AltaPuntoVentaCommand(Actor, 2, " Norte "), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(enUso ? ["CAT_PUNTO_VENTA_NUMERO_EN_USO"] : []);
        await _puntos.Received(enUso ? 0 : 1).AddAsync(
            Arg.Is<PuntoVenta>(p => p.Numero == 2 && p.Descripcion == "Norte" && p.Activo && p.CreateUserId == Actor), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(1, true, false, null)]
    [InlineData(5, false, false, null)]
    [InlineData(5, true, false, "CAT_PUNTO_VENTA_NUMERO_USADO")]
    [InlineData(5, false, true, "CAT_PUNTO_VENTA_NUMERO_EN_USO")]
    public async Task El_numero_solo_cambia_si_no_numero_nada_y_esta_libre(short numero, bool numeroAlgo, bool enUso, string? error)
    {
        _puntos.TieneNumeracionAsync(1, Arg.Any<CancellationToken>()).Returns(numeroAlgo);
        _puntos.ExisteNumeroAsync(numero, PuntoId, Arg.Any<CancellationToken>()).Returns(enUso);

        var resultado = await new UpdatePuntoVentaUseCase(_unidad, _puntos)
            .ExecuteAsync(new ModificacionPuntoVentaCommand(Actor, PuntoId, numero, " Otro ", false, Version), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(error is null ? [] : [error]);
        await _puntos.Received(error is null ? 1 : 0).UpdateAsync(Arg.Is<PuntoVenta>(p => p.Id == PuntoId && p.Numero == numero
            && p.Descripcion == "Otro" && !p.Activo && p.UpdatedUserId == Actor && p.RowVersion == Version), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Solo_se_da_de_baja_si_ninguna_sucursal_lo_usa(bool enUso)
    {
        _puntos.LoUsanSucursalesAsync(PuntoId, Arg.Any<CancellationToken>()).Returns(enUso);

        var resultado = await new DeletePuntoVentaUseCase(_puntos).ExecuteAsync(new BajaPuntoVentaCommand(Actor, PuntoId, Version), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(enUso ? ["CAT_PUNTO_VENTA_EN_USO"] : []);
        await _puntos.Received(enUso ? 0 : 1).SoftDeleteAsync(Actor, PuntoId, Version, Arg.Any<CancellationToken>());
    }
}
