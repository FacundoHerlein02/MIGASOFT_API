using BizCore.Interfaces;
using BizCore.Results;
using BizEnvases.Commands;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.UseCases;
using NSubstitute;

namespace TestsUnidad.Envases;

/// <summary>Ramas del alta y la modificación de envases: código único, usuario, versión y envase inexistente.</summary>
public class AbmEnvaseUseCaseTests
{
    private const int Usuario = 7;
    private static readonly byte[] Version = [1, 2, 3];

    private readonly IReadOnlyRepository<Envase, int> _lectura = Substitute.For<IReadOnlyRepository<Envase, int>>();
    private readonly IGenericRepository<Envase> _escritura = Substitute.For<IGenericRepository<Envase>>();
    private readonly IReferenciasEnvase _referencias = Substitute.For<IReferenciasEnvase>();
    private readonly AddEnvaseUseCase _alta;
    private readonly UpdateEnvaseUseCase _modificacion;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public AbmEnvaseUseCaseTests()
    {
        _alta = new AddEnvaseUseCase(_escritura, _referencias);
        _modificacion = new UpdateEnvaseUseCase(_lectura, _escritura, _referencias);
        _escritura.AddAsync(Arg.Any<Envase>(), Arg.Any<CancellationToken>()).Returns(ll => Result<Envase>.Success(ll.Arg<Envase>()));
        _escritura.UpdateAsync(Arg.Any<Envase>(), Arg.Any<CancellationToken>()).Returns(ll => Result<Envase>.Success(ll.Arg<Envase>()));
        _lectura.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(ll => Result<Envase>.Success(new Envase { Id = ll.Arg<int>(), Codigo = "B20", Descripcion = "Bidón" }));
    }

    private static AltaEnvaseCommand Alta() => new(Usuario, " B20 ", " Bidón 20 L ");

    private static ModificacionEnvaseCommand Modificacion(byte[]? version = null) =>
        new(Usuario, 5, version ?? Version, " B20 ", " Bidón 20 L ");

    private void CodigoExistente() =>
        _referencias.ExisteCodigoAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>()).Returns(true);

    [Fact]
    public async Task Alta_guarda_sin_espacios_con_el_usuario_que_crea_y_busca_el_duplicado_ya_normalizado()
    {
        var resultado = await _alta.ExecuteAsync(Alta(), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        await _referencias.Received(1).ExisteCodigoAsync("B20", null, Arg.Any<CancellationToken>());
        await _escritura.Received(1).AddAsync(
            Arg.Is<Envase>(e => e.Codigo == "B20" && e.Descripcion == "Bidón 20 L" && e.CreateUserId == Usuario),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Alta_con_codigo_existente_devuelve_conflicto_sin_guardar()
    {
        CodigoExistente();

        var resultado = await _alta.ExecuteAsync(Alta(), _ct);

        resultado.Errors.ShouldBe([Errors.Envases.CodigoDuplicado]);
        _escritura.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Modificacion_sin_version_devuelve_version_requerida_sin_leer_ni_guardar()
    {
        var resultado = await _modificacion.ExecuteAsync(Modificacion([]), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.VersionRequerida]);
        _lectura.ReceivedCalls().ShouldBeEmpty();
        _escritura.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Modificacion_de_un_envase_inexistente_devuelve_su_404()
    {
        _lectura.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(Result<Envase>.Failure(Errors.Envases.EnvaseNoEncontrado(5)));

        var resultado = await _modificacion.ExecuteAsync(Modificacion(), _ct);

        resultado.Errors.Single().Code.ShouldBe("ENV_NO_ENCONTRADO");
        _escritura.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Modificacion_guarda_con_el_usuario_y_la_version_de_la_UI_excluyendo_al_propio_envase_del_duplicado()
    {
        var resultado = await _modificacion.ExecuteAsync(Modificacion(), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        await _referencias.Received(1).ExisteCodigoAsync("B20", 5, Arg.Any<CancellationToken>());
        await _escritura.Received(1).UpdateAsync(
            Arg.Is<Envase>(e => e.Id == 5 && e.Codigo == "B20" && e.UpdatedUserId == Usuario && e.RowVersion == Version),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Modificacion_al_codigo_de_otro_envase_devuelve_conflicto_sin_guardar()
    {
        CodigoExistente();

        var resultado = await _modificacion.ExecuteAsync(Modificacion(), _ct);

        resultado.Errors.ShouldBe([Errors.Envases.CodigoDuplicado]);
        _escritura.ReceivedCalls().ShouldBeEmpty();
    }
}
