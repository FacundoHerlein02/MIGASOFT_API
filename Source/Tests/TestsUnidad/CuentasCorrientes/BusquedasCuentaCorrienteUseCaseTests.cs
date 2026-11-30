using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;
using BizCuentasCorrientes.UseCases;
using NSubstitute;

namespace TestsUnidad.CuentasCorrientes;

public class BusquedasCuentaCorrienteUseCaseTests
{
    private readonly IClienteCuentaCorrienteRepository _repositorio = Substitute.For<IClienteCuentaCorrienteRepository>();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Browse_con_parametros_invalidos_devuelve_400_sin_consultar()
    {
        var resultado = await new BrowseCuentasCorrientesUseCase(_repositorio)
            .ExecuteAsync(new BusquedaCuentasCorrientesCommand("a", 10, null), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.ParametrosInvalidos]);
        _repositorio.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Browse_valido_busca_con_el_texto_recortado_y_la_moneda()
    {
        _repositorio.BrowseAsync("ab", 2, 10, Arg.Any<CancellationToken>()).Returns([]);

        var resultado = await new BrowseCuentasCorrientesUseCase(_repositorio)
            .ExecuteAsync(new BusquedaCuentasCorrientesCommand("  ab  ", 10, 2), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        await _repositorio.Received(1).BrowseAsync("ab", 2, 10, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0, "ab", 10)]
    [InlineData(1, "a", 10)]
    [InlineData(1, "ab", 0)]
    public async Task Clientes_sin_cuenta_exige_moneda_y_parametros_validos(int monedaId, string texto, int limite)
    {
        var resultado = await new BuscarClientesSinCuentaUseCase(_repositorio)
            .ExecuteAsync(new BusquedaClientesSinCuentaCommand(monedaId, texto, limite), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.ParametrosInvalidos]);
        _repositorio.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Clientes_sin_cuenta_valido_busca_con_el_texto_recortado()
    {
        IReadOnlyList<ClienteSinCuenta> clientes = [new(10, "C010", "Cliente de prueba", "20-12345678-6")];
        _repositorio.BuscarClientesSinCuentaAsync(1, "ab", 10, Arg.Any<CancellationToken>()).Returns(clientes);

        var resultado = await new BuscarClientesSinCuentaUseCase(_repositorio)
            .ExecuteAsync(new BusquedaClientesSinCuentaCommand(1, " ab ", 10), _ct);

        resultado.Value.ShouldBe(clientes);
    }
}
