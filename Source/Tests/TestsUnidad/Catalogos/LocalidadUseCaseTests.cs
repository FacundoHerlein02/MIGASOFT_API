using BizCatalogos.Commands;
using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCatalogos.UseCases;
using BizCore.Results;
using NSubstitute;

namespace TestsUnidad.Catalogos;

/// <summary>Ramas del ABM de localidades: provincia vigente, nombre único en la provincia y baja solo sin clientes.</summary>
public class LocalidadUseCaseTests
{
    private const int Actor = 7;
    private const int LocalidadId = 4;
    private const int ProvinciaId = 3;
    private static readonly byte[] Version = [1, 2, 3];

    private readonly ILocalidadRepository _localidades = Substitute.For<ILocalidadRepository>();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public LocalidadUseCaseTests()
    {
        _localidades.GetByIdAsync(LocalidadId, Arg.Any<CancellationToken>()).Returns(Result<Localidad>.Success(
            new Localidad { Id = LocalidadId, ProvinciaId = ProvinciaId, Nombre = "Bell Ville", Activo = true }));
        _localidades.ExisteProvinciaAsync(ProvinciaId, Arg.Any<CancellationToken>()).Returns(true);
        _localidades.AddAsync(Arg.Any<Localidad>(), Arg.Any<CancellationToken>()).Returns(l => Result<Localidad>.Success(l.Arg<Localidad>()));
        _localidades.UpdateAsync(Arg.Any<Localidad>(), Arg.Any<CancellationToken>()).Returns(l => Result<Localidad>.Success(l.Arg<Localidad>()));
        _localidades.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
    }

    [Fact]
    public async Task Alta_guarda_activa_y_con_el_nombre_recortado()
    {
        (await new AddLocalidadUseCase(_localidades).ExecuteAsync(new AltaLocalidadCommand(Actor, ProvinciaId, " Villa María "), _ct))
            .IsSuccess.ShouldBeTrue();

        await _localidades.Received(1).ExisteNombreAsync(ProvinciaId, "Villa María", null, Arg.Any<CancellationToken>());
        await _localidades.Received(1).AddAsync(
            Arg.Is<Localidad>(l => l.ProvinciaId == ProvinciaId && l.Nombre == "Villa María" && l.Activo && l.CreateUserId == Actor),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Alta_en_una_provincia_que_no_existe_o_con_nombre_repetido_no_guarda()
    {
        _localidades.ExisteNombreAsync(ProvinciaId, "Repetida", null, Arg.Any<CancellationToken>()).Returns(true);
        var alta = new AddLocalidadUseCase(_localidades);

        (await alta.ExecuteAsync(new AltaLocalidadCommand(Actor, 99, "Villa María"), _ct)).Errors.Single().Code.ShouldBe("CAT_REFERENCIA_INEXISTENTE");
        (await alta.ExecuteAsync(new AltaLocalidadCommand(Actor, ProvinciaId, "Repetida"), _ct)).Errors.Single().Code.ShouldBe("CAT_LOCALIDAD_DUPLICADA");

        await _localidades.DidNotReceive().AddAsync(Arg.Any<Localidad>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Modificar_conserva_la_provincia_y_no_se_compara_consigo_misma()
    {
        (await new UpdateLocalidadUseCase(_localidades).ExecuteAsync(new ModificacionLocalidadCommand(Actor, LocalidadId, " Otra ", false, Version), _ct))
            .IsSuccess.ShouldBeTrue();

        await _localidades.Received(1).ExisteNombreAsync(ProvinciaId, "Otra", LocalidadId, Arg.Any<CancellationToken>());
        await _localidades.Received(1).UpdateAsync(
            Arg.Is<Localidad>(l => l.Id == LocalidadId && l.ProvinciaId == ProvinciaId && l.Nombre == "Otra" && !l.Activo && l.UpdatedUserId == Actor && l.RowVersion == Version),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Solo_se_da_de_baja_si_ningun_cliente_la_usa(bool enUso)
    {
        _localidades.LaUsanClientesAsync(LocalidadId, Arg.Any<CancellationToken>()).Returns(enUso);

        var resultado = await new DeleteLocalidadUseCase(_localidades).ExecuteAsync(new BajaLocalidadCommand(Actor, LocalidadId, Version), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(enUso ? ["CAT_LOCALIDAD_EN_USO"] : []);
        await _localidades.Received(enUso ? 0 : 1).SoftDeleteAsync(Actor, LocalidadId, Version, Arg.Any<CancellationToken>());
    }
}
