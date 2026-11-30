using BizCore.Results;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;
using BizCuentasCorrientes.UseCases;
using NSubstitute;
using static TestsUnidad.CuentasCorrientes.DatosCuentaCorriente;

namespace TestsUnidad.CuentasCorrientes;

public class GetAutorizadosCuentaCorrienteUseCaseTests
{
    private const int CuentaId = 55;

    private readonly IClienteCuentaCorrienteRepository _cuentas = Substitute.For<IClienteCuentaCorrienteRepository>();
    private readonly IAutorizadoCuentaCorrienteRepository _autorizados = Substitute.For<IAutorizadoCuentaCorrienteRepository>();
    private readonly GetAutorizadosCuentaCorrienteUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public GetAutorizadosCuentaCorrienteUseCaseTests() =>
        _casoDeUso = new GetAutorizadosCuentaCorrienteUseCase(_cuentas, _autorizados);

    [Fact]
    public async Task Cuenta_inexistente_devuelve_404_y_no_una_lista_vacia()
    {
        _cuentas.GetDetalleAsync(CuentaId, Arg.Any<CancellationToken>())
            .Returns(Result<CuentaCorrienteDetalle>.Failure(Errors.CuentasCorrientes.NoEncontrada));

        var resultado = await _casoDeUso.ExecuteAsync(CuentaId, _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.NoEncontrada]);
        _autorizados.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Cuenta_existente_devuelve_sus_autorizados()
    {
        _cuentas.GetDetalleAsync(CuentaId, Arg.Any<CancellationToken>()).Returns(Result<CuentaCorrienteDetalle>.Success(Detalle(CuentaId)));
        _autorizados.GetByCuentaAsync(CuentaId, Arg.Any<CancellationToken>()).Returns([Autorizado(80, CuentaId, 20)]);

        var resultado = await _casoDeUso.ExecuteAsync(CuentaId, _ct);

        resultado.Value!.Select(a => a.Id).ShouldBe([80]);
    }
}
