using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;
using BizCuentasCorrientes.UseCases;
using NSubstitute;
using static TestsUnidad.CuentasCorrientes.DatosCuentaCorriente;

namespace TestsUnidad.CuentasCorrientes;

public class DeleteCuentaCorrienteUseCaseTests
{
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IClienteCuentaCorrienteRepository _repositorio = Substitute.For<IClienteCuentaCorrienteRepository>();
    private readonly IReferenciasCuentaCorriente _referencias = Substitute.For<IReferenciasCuentaCorriente>();
    private readonly DeleteCuentaCorrienteUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public DeleteCuentaCorrienteUseCaseTests()
    {
        _casoDeUso = new DeleteCuentaCorrienteUseCase(_unitOfWork, _repositorio, _referencias);

        // La transacción falsa ejecuta la operación tal cual: así se ve qué corre adentro.
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>())
            .Returns(llamada => llamada.Arg<Func<CancellationToken, Task<Result>>>()(llamada.Arg<CancellationToken>()));
        _repositorio.GetDetalleAsync(55, Arg.Any<CancellationToken>()).Returns(Result<CuentaCorrienteDetalle>.Success(Detalle(55)));
    }

    private static BajaCuentaCorrienteCommand Baja(int userId = UsuarioValido, byte[]? version = null) =>
        new(userId, Id: 55, RowVersion: version ?? VersionVista);

    [Fact]
    public async Task Sin_usuario_devuelve_usuario_requerido()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Baja(userId: 0), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.UsuarioRequerido]);
        _repositorio.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Sin_version_devuelve_version_requerida()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Baja(version: []), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.VersionRequerida]);
        _repositorio.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Cuenta_inexistente_devuelve_404_sin_mirar_la_deuda()
    {
        _repositorio.GetDetalleAsync(55, Arg.Any<CancellationToken>())
            .Returns(Result<CuentaCorrienteDetalle>.Failure(Errors.CuentasCorrientes.NoEncontrada));

        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.NoEncontrada]);
        _referencias.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Cuenta_con_deuda_devuelve_422_y_no_la_borra()
    {
        _referencias.TieneDeudaPendienteAsync(55, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.TieneDeuda]);
        await _repositorio.DidNotReceive().SoftDeleteAsync(
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Baja_valida_corre_dentro_de_la_transaccion_con_la_version_de_la_UI()
    {
        _repositorio.SoftDeleteAsync(UsuarioValido, 55, VersionVista, Arg.Any<CancellationToken>()).Returns(Result.Success());

        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        await _unitOfWork.Received(1).ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>());
        // La deuda se mira con la cuenta ya bloqueada: antes, una venta en curso podría agregarla después de mirarla.
        Received.InOrder(() =>
        {
            _repositorio.BloquearAsync(55, Arg.Any<CancellationToken>());
            _referencias.TieneDeudaPendienteAsync(55, Arg.Any<CancellationToken>());
            _repositorio.SoftDeleteAsync(UsuarioValido, 55, VersionVista, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Si_otro_usuario_la_modifico_propaga_el_conflicto()
    {
        _repositorio.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Generales.RegistroModificado));

        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.RegistroModificado]);
    }
}
