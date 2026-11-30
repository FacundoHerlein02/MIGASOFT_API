using BizCore.Interfaces;
using BizCore.Results;
using BizEnvases.Commands;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.UseCases;
using NSubstitute;

namespace TestsUnidad.Envases;

/// <summary>Ramas de la baja de envases: usuario, versión, envase inexistente y lo que impide darlo de baja.</summary>
public class DeleteEnvaseUseCaseTests
{
    private const int Usuario = 7;
    private const int EnvaseId = 5;
    private static readonly byte[] Version = [1, 2, 3];

    private readonly IReadOnlyRepository<Envase, int> _lectura = Substitute.For<IReadOnlyRepository<Envase, int>>();
    private readonly IEnvaseRepository _envases = Substitute.For<IEnvaseRepository>();
    private readonly IReferenciasEnvase _referencias = Substitute.For<IReferenciasEnvase>();
    private readonly DeleteEnvaseUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public DeleteEnvaseUseCaseTests()
    {
        _casoDeUso = new DeleteEnvaseUseCase(_lectura, _envases, _referencias);
        _lectura.GetByIdAsync(EnvaseId, Arg.Any<CancellationToken>())
            .Returns(Result<Envase>.Success(new Envase { Id = EnvaseId, Codigo = "B20", Descripcion = "Bidón" }));
        _envases.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
    }

    private static BajaEnvaseCommand Baja(int userId = Usuario, byte[]? version = null) => new(userId, EnvaseId, version ?? Version);

    [Fact]
    public async Task Sin_usuario_o_sin_version_no_consulta_nada()
    {
        (await _casoDeUso.ExecuteAsync(Baja(userId: 0), _ct)).Errors.ShouldBe([Errors.Generales.UsuarioRequerido]);
        (await _casoDeUso.ExecuteAsync(Baja(version: []), _ct)).Errors.ShouldBe([Errors.Generales.VersionRequerida]);
        _lectura.ReceivedCalls().ShouldBeEmpty();
        _envases.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Envase_inexistente_devuelve_su_404_sin_consultar_restricciones()
    {
        _lectura.GetByIdAsync(EnvaseId, Arg.Any<CancellationToken>())
            .Returns(Result<Envase>.Failure(Errors.Envases.EnvaseNoEncontrado(EnvaseId)));

        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.Errors.Single().Code.ShouldBe("ENV_NO_ENCONTRADO");
        _referencias.ReceivedCalls().ShouldBeEmpty();
        _envases.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Con_stock_y_adeudado_por_clientes_devuelve_los_dos_motivos_sin_borrar()
    {
        _referencias.TieneStockAsync(EnvaseId, Arg.Any<CancellationToken>()).Returns(true);
        _referencias.LoAdeudanClientesAsync(EnvaseId, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.Errors.ShouldBe([Errors.Envases.ConStock, Errors.Envases.AdeudadoPorClientes]);
        _envases.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Baja_valida_borra_con_el_usuario_y_la_version_de_la_UI()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        await _envases.Received(1).SoftDeleteAsync(Usuario, EnvaseId, Version, Arg.Any<CancellationToken>());
    }
}
