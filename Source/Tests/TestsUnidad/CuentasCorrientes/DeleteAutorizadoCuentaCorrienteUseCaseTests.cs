using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;
using BizCuentasCorrientes.UseCases;
using NSubstitute;
using static TestsUnidad.CuentasCorrientes.DatosCuentaCorriente;

namespace TestsUnidad.CuentasCorrientes;

public class DeleteAutorizadoCuentaCorrienteUseCaseTests
{
    private const int CuentaId = 55;
    private const int Id = 80;
    private const int ClienteAutorizado = 20;

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IClienteCuentaCorrienteRepository _cuentas = Substitute.For<IClienteCuentaCorrienteRepository>();
    private readonly IAutorizadoCuentaCorrienteRepository _autorizados = Substitute.For<IAutorizadoCuentaCorrienteRepository>();
    private readonly IReferenciasCuentaCorriente _referencias = Substitute.For<IReferenciasCuentaCorriente>();
    private readonly DeleteAutorizadoCuentaCorrienteUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public DeleteAutorizadoCuentaCorrienteUseCaseTests()
    {
        _casoDeUso = new DeleteAutorizadoCuentaCorrienteUseCase(_unitOfWork, _cuentas, _autorizados, _referencias);

        // La transacción falsa ejecuta la operación tal cual.
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>())
            .Returns(llamada => llamada.Arg<Func<CancellationToken, Task<Result>>>()(llamada.Arg<CancellationToken>()));

        _autorizados.GetDetalleAsync(CuentaId, Id, Arg.Any<CancellationToken>())
            .Returns(Result<AutorizadoDetalle>.Success(Autorizado(Id, CuentaId, ClienteAutorizado)));
        _autorizados.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
    }

    private static BajaAutorizadoCommand Baja(int userId = UsuarioValido, byte[]? version = null) =>
        new(userId, CuentaId, Id, version ?? VersionVista);

    [Fact]
    public async Task Sin_usuario_devuelve_usuario_requerido()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Baja(userId: 0), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.UsuarioRequerido]);
        _autorizados.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Sin_version_devuelve_version_requerida()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Baja(version: []), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.VersionRequerida]);
        _autorizados.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Autorizado_inexistente_devuelve_404_sin_mirar_la_deuda()
    {
        _autorizados.GetDetalleAsync(CuentaId, Id, Arg.Any<CancellationToken>())
            .Returns(Result<AutorizadoDetalle>.Failure(Errors.CuentasCorrientes.AutorizadoNoEncontrado));

        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.AutorizadoNoEncontrado]);
        _referencias.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Con_deuda_propia_en_la_cuenta_devuelve_422_y_no_lo_desvincula()
    {
        _referencias.TieneDeudaPendienteDeClienteAsync(CuentaId, ClienteAutorizado, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.AutorizadoConDeuda]);
        await _autorizados.DidNotReceive().SoftDeleteAsync(
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sin_deuda_lo_desvincula_con_la_version_de_la_UI()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        // La deuda se mira con la cuenta ya bloqueada, y por el cliente del autorizado, no por su Id.
        Received.InOrder(() =>
        {
            _cuentas.BloquearAsync(CuentaId, Arg.Any<CancellationToken>());
            _referencias.TieneDeudaPendienteDeClienteAsync(CuentaId, ClienteAutorizado, Arg.Any<CancellationToken>());
            _autorizados.SoftDeleteAsync(UsuarioValido, Id, VersionVista, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Si_otro_usuario_lo_modifico_propaga_el_conflicto()
    {
        _autorizados.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Generales.RegistroModificado));

        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.RegistroModificado]);
    }
}
