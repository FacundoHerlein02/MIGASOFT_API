using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;
using BizCuentasCorrientes.UseCases;
using NSubstitute;
using static TestsUnidad.CuentasCorrientes.DatosCuentaCorriente;

namespace TestsUnidad.CuentasCorrientes;

public class AddAutorizadoCuentaCorrienteUseCaseTests
{
    private const int CuentaId = 55;
    private const int ClienteAutorizado = 20;
    private const int NuevoId = 80;

    private readonly IClienteCuentaCorrienteRepository _cuentas = Substitute.For<IClienteCuentaCorrienteRepository>();
    private readonly IAutorizadoCuentaCorrienteRepository _autorizados = Substitute.For<IAutorizadoCuentaCorrienteRepository>();
    private readonly IReferenciasCuentaCorriente _referencias = Substitute.For<IReferenciasCuentaCorriente>();
    private readonly AddAutorizadoCuentaCorrienteUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public AddAutorizadoCuentaCorrienteUseCaseTests()
    {
        _casoDeUso = new AddAutorizadoCuentaCorrienteUseCase(_cuentas, _autorizados, _referencias);

        // Por defecto la cuenta existe (titular TitularId), el cliente existe y todavía no está autorizado.
        _cuentas.GetDetalleAsync(CuentaId, Arg.Any<CancellationToken>()).Returns(Result<CuentaCorrienteDetalle>.Success(Detalle(CuentaId)));
        _referencias.ExisteClienteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(true);
        _referencias.EsAutorizadoAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(false);
        _autorizados.AddAsync(Arg.Any<int>(), Arg.Any<ClienteCuentaCorrienteAutorizado>(), Arg.Any<CancellationToken>())
            .Returns(llamada =>
            {
                var autorizado = llamada.Arg<ClienteCuentaCorrienteAutorizado>();
                autorizado.Id = NuevoId;
                return Result<ClienteCuentaCorrienteAutorizado>.Success(autorizado);
            });
        _autorizados.GetDetalleAsync(CuentaId, NuevoId, Arg.Any<CancellationToken>())
            .Returns(Result<AutorizadoDetalle>.Success(Autorizado(NuevoId, CuentaId, ClienteAutorizado)));
    }

    private static AltaAutorizadoCommand Alta(int userId = UsuarioValido, int clienteId = ClienteAutorizado) =>
        new(userId, CuentaId, clienteId, Observaciones: "hijo del titular");

    [Fact]
    public async Task Sin_usuario_devuelve_usuario_requerido_y_no_consulta_nada()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Alta(userId: 0), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.UsuarioRequerido]);
        _cuentas.ReceivedCalls().ShouldBeEmpty();
        _autorizados.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Cuenta_inexistente_devuelve_404_sin_validar_el_cliente()
    {
        _cuentas.GetDetalleAsync(CuentaId, Arg.Any<CancellationToken>())
            .Returns(Result<CuentaCorrienteDetalle>.Failure(Errors.CuentasCorrientes.NoEncontrada));

        var resultado = await _casoDeUso.ExecuteAsync(Alta(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.NoEncontrada]);
        _referencias.ReceivedCalls().ShouldBeEmpty();
        _autorizados.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Cliente_inexistente_devuelve_referencia_inexistente()
    {
        _referencias.ExisteClienteAsync(ClienteAutorizado, Arg.Any<CancellationToken>()).Returns(false);

        var resultado = await _casoDeUso.ExecuteAsync(Alta(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.ReferenciaInexistente("el cliente", ClienteAutorizado)]);
        _autorizados.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task El_titular_no_puede_ser_autorizado_de_su_propia_cuenta()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Alta(clienteId: TitularId), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.AutorizadoEsTitular]);
        _autorizados.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Cliente_ya_autorizado_devuelve_duplicado()
    {
        _referencias.EsAutorizadoAsync(CuentaId, ClienteAutorizado, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _casoDeUso.ExecuteAsync(Alta(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.AutorizadoDuplicado]);
        _autorizados.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Acumula_todos_los_errores_de_validacion()
    {
        _referencias.ExisteClienteAsync(TitularId, Arg.Any<CancellationToken>()).Returns(false);
        _referencias.EsAutorizadoAsync(CuentaId, TitularId, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _casoDeUso.ExecuteAsync(Alta(clienteId: TitularId), _ct);

        resultado.Errors.ShouldBe(
        [
            Errors.CuentasCorrientes.ReferenciaInexistente("el cliente", TitularId),
            Errors.CuentasCorrientes.AutorizadoEsTitular,
            Errors.CuentasCorrientes.AutorizadoDuplicado
        ]);
    }

    [Fact]
    public async Task Alta_valida_lo_guarda_activo_en_la_cuenta_y_devuelve_su_detalle()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Alta(), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        resultado.Value!.Id.ShouldBe(NuevoId);
        await _autorizados.Received(1).AddAsync(UsuarioValido,
            Arg.Is<ClienteCuentaCorrienteAutorizado>(a => a.ClienteCuentaCorrienteId == CuentaId
                && a.ClienteId == ClienteAutorizado && a.Activo && a.Observaciones == "hijo del titular"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_otra_alta_igual_gano_la_carrera_propaga_el_duplicado_del_repositorio()
    {
        _autorizados.AddAsync(Arg.Any<int>(), Arg.Any<ClienteCuentaCorrienteAutorizado>(), Arg.Any<CancellationToken>())
            .Returns(Result<ClienteCuentaCorrienteAutorizado>.Failure(Errors.CuentasCorrientes.AutorizadoDuplicado));

        var resultado = await _casoDeUso.ExecuteAsync(Alta(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.AutorizadoDuplicado]);
        await _autorizados.DidNotReceive().GetDetalleAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Al_consumidor_final_no_se_lo_autoriza()
    {
        _referencias.EsConsumidorFinalAsync(ClienteAutorizado, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _casoDeUso.ExecuteAsync(Alta(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.ConsumidorFinal]);
        _autorizados.ReceivedCalls().ShouldBeEmpty();
    }
}
