using BizClientes.Commands;
using BizClientes.Interfaces;
using BizClientes.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Interfaces;
using NSubstitute;
using static TestsUnidad.Clientes.DatosCliente;

namespace TestsUnidad.Clientes;

public class DeleteClienteUseCaseTests
{
    private const int ClienteId = 1;

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IClienteRepository _clientes = Substitute.For<IClienteRepository>();
    private readonly IRestriccionesBajaCliente _restricciones = Substitute.For<IRestriccionesBajaCliente>();
    private readonly IReferenciasCliente _referencias = Substitute.For<IReferenciasCliente>();
    private readonly IClienteCuentaCorrienteRepository _cuentas = Substitute.For<IClienteCuentaCorrienteRepository>();
    private readonly DeleteClienteUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public DeleteClienteUseCaseTests()
    {
        _casoDeUso = new DeleteClienteUseCase(_unitOfWork, _clientes, _restricciones, _referencias, _cuentas);

        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>())
            .Returns(llamada => llamada.Arg<Func<CancellationToken, Task<Result>>>()(llamada.Arg<CancellationToken>()));
        _clientes.ExisteAsync(ClienteId, Arg.Any<CancellationToken>()).Returns(true);
        _clientes.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
    }

    private static BajaClienteCommand Baja(int userId = UsuarioValido, byte[]? version = null) =>
        new(userId, ClienteId, version ?? VersionVista);

    [Fact]
    public async Task Sin_usuario_o_sin_version_no_consulta_nada()
    {
        (await _casoDeUso.ExecuteAsync(Baja(userId: 0), _ct)).Errors.Select(e => e.Code).ShouldBe(["CLI_USUARIO_REQUERIDO"]);
        (await _casoDeUso.ExecuteAsync(Baja(version: []), _ct)).Errors.ShouldBe([Errors.Generales.VersionRequerida]);
        _clientes.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Cliente_inexistente_devuelve_404()
    {
        _clientes.ExisteAsync(ClienteId, Arg.Any<CancellationToken>()).Returns(false);

        (await _casoDeUso.ExecuteAsync(Baja(), _ct)).Errors.ShouldBe([Errors.Clientes.NoEncontrado]);
        _restricciones.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Si_adeuda_y_es_el_consumidor_final_de_una_sucursal_devuelve_todos_los_motivos_y_no_borra()
    {
        _restricciones.TieneEnvasesAdeudadosAsync(ClienteId, Arg.Any<CancellationToken>()).Returns(true);
        _restricciones.TieneDeudaPendienteAsync(ClienteId, Arg.Any<CancellationToken>()).Returns(true);
        _referencias.EsConsumidorFinalDeSucursalAsync(ClienteId, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(["CLI_ADEUDA_ENVASES", "CLI_DEUDA_CUENTA_CORRIENTE", "CLI_CONSUMIDOR_FINAL_DE_SUCURSAL"]);
        await _clientes.DidNotReceive().SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>());
        await _cuentas.DidNotReceive().SoftDeleteByClienteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Baja_valida_borra_el_cliente_y_despues_sus_cuentas_en_la_misma_transaccion()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Baja(), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        Received.InOrder(() =>
        {
            // La deuda se mira con las cuentas ya bloqueadas.
            _cuentas.BloquearDeClienteAsync(ClienteId, Arg.Any<CancellationToken>());
            _restricciones.TieneDeudaPendienteAsync(ClienteId, Arg.Any<CancellationToken>());
            _clientes.SoftDeleteAsync(UsuarioValido, ClienteId, VersionVista, Arg.Any<CancellationToken>());
            _cuentas.SoftDeleteByClienteAsync(UsuarioValido, ClienteId, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Si_otro_usuario_modifico_el_cliente_no_borra_las_cuentas()
    {
        _clientes.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Generales.RegistroModificado));

        (await _casoDeUso.ExecuteAsync(Baja(), _ct)).Errors.ShouldBe([Errors.Generales.RegistroModificado]);
        await _cuentas.DidNotReceive().SoftDeleteByClienteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }
}
