using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;
using BizCuentasCorrientes.UseCases;
using NSubstitute;
using static TestsUnidad.CuentasCorrientes.DatosCuentaCorriente;

namespace TestsUnidad.CuentasCorrientes;

public class AddCuentaCorrienteUseCaseTests
{
    private readonly IClienteCuentaCorrienteRepository _repositorio = Substitute.For<IClienteCuentaCorrienteRepository>();
    private readonly IReferenciasCuentaCorriente _referencias = Substitute.For<IReferenciasCuentaCorriente>();
    private readonly AddCuentaCorrienteUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public AddCuentaCorrienteUseCaseTests()
    {
        _casoDeUso = new AddCuentaCorrienteUseCase(_repositorio, _referencias);

        // Por defecto el cliente y la moneda existen y el cliente no tiene cuenta en esa moneda.
        _referencias.ExisteClienteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(true);
        _referencias.ExisteMonedaAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(true);
        _referencias.ExisteCuentaAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(false);
    }

    private static AltaCuentaCorrienteCommand Alta(int userId = UsuarioValido) =>
        new(userId, ClienteId: 10, MonedaId: 1, LimiteCredito: 1000m, Observaciones: "alta");

    [Fact]
    public async Task Sin_usuario_devuelve_usuario_requerido_y_no_consulta_nada()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Alta(userId: 0), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.UsuarioRequerido]);
        _referencias.ReceivedCalls().ShouldBeEmpty();
        _repositorio.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Acumula_todos_los_errores_de_validacion_y_no_inserta()
    {
        _referencias.ExisteClienteAsync(10, Arg.Any<CancellationToken>()).Returns(false);
        _referencias.ExisteMonedaAsync(1, Arg.Any<CancellationToken>()).Returns(false);
        _referencias.ExisteCuentaAsync(10, 1, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _casoDeUso.ExecuteAsync(Alta(), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(
            ["CCT_REFERENCIA_INEXISTENTE", "CCT_REFERENCIA_INEXISTENTE", "CCT_CUENTA_DUPLICADA"]);
        _repositorio.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Alta_valida_inserta_la_cuenta_activa_y_devuelve_el_detalle_con_su_version()
    {
        var insertada = new ClienteCuentaCorriente { Id = 55 };
        _repositorio.AddAsync(UsuarioValido, Arg.Any<ClienteCuentaCorriente>(), Arg.Any<CancellationToken>())
            .Returns(Result<ClienteCuentaCorriente>.Success(insertada));
        _repositorio.GetDetalleAsync(55, Arg.Any<CancellationToken>())
            .Returns(Result<CuentaCorrienteDetalle>.Success(Detalle(55)));

        var resultado = await _casoDeUso.ExecuteAsync(Alta(), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        resultado.Value!.Id.ShouldBe(55);
        resultado.Value.RowVersion.ShouldBe(VersionVista);
        await _repositorio.Received(1).AddAsync(UsuarioValido, Arg.Is<ClienteCuentaCorriente>(c =>
            c.ClienteId == 10 && c.MonedaId == 1 && c.LimiteCredito == 1000m && c.Observaciones == "alta" && c.Activo),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_el_indice_unico_frena_el_alta_propaga_el_error_sin_leer_el_detalle()
    {
        _repositorio.AddAsync(Arg.Any<int>(), Arg.Any<ClienteCuentaCorriente>(), Arg.Any<CancellationToken>())
            .Returns(Result<ClienteCuentaCorriente>.Failure(Errors.CuentasCorrientes.CuentaDuplicada));

        var resultado = await _casoDeUso.ExecuteAsync(Alta(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.CuentaDuplicada]);
        await _repositorio.DidNotReceive().GetDetalleAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Al_consumidor_final_no_se_le_abre_una_cuenta()
    {
        _referencias.EsConsumidorFinalAsync(10, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await _casoDeUso.ExecuteAsync(Alta(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.ConsumidorFinal]);
        _repositorio.ReceivedCalls().ShouldBeEmpty();
    }
}
