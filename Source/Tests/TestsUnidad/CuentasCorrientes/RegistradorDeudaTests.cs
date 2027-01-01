using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Domain;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;
using BizCuentasCorrientes.UseCases;
using NSubstitute;
using static TestsUnidad.CuentasCorrientes.DatosCuentaCorriente;

namespace TestsUnidad.CuentasCorrientes;

/// <summary>Quién puede comprar con una cuenta y hasta cuánto.</summary>
public class RegistradorDeudaTests
{
    private const int CuentaId = 55;
    private const int Pesos = 1;
    private const int OtroCliente = 20;

    private readonly IClienteCuentaCorrienteRepository _cuentas = Substitute.For<IClienteCuentaCorrienteRepository>();
    private readonly IReferenciasCuentaCorriente _referencias = Substitute.For<IReferenciasCuentaCorriente>();
    private readonly RegistradorDeuda _registrador;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public RegistradorDeudaTests()
    {
        _registrador = new RegistradorDeuda(_cuentas, _referencias, Substitute.For<ICuotaRepository>());
        LaCuentaEs(Detalle(CuentaId));
    }

    private void LaCuentaEs(CuentaCorrienteDetalle detalle) =>
        _cuentas.GetDetalleAsync(CuentaId, Arg.Any<CancellationToken>()).Returns(Result<CuentaCorrienteDetalle>.Success(detalle));

    private async Task<IReadOnlyList<AppError>> ErroresAsync(decimal deuda = 100m, int cliente = TitularId, int moneda = Pesos) =>
        (await _registrador.AutorizarAsync(new CompraCuentaCorriente(CuentaId, cliente, moneda, deuda), _ct)).Errors;

    [Fact]
    public async Task Bloquea_la_cuenta_antes_de_leer_la_deuda()
    {
        (await ErroresAsync()).ShouldBeEmpty();

        Received.InOrder(() =>
        {
            _cuentas.BloquearAsync(CuentaId, Arg.Any<CancellationToken>());
            _cuentas.GetDetalleAsync(CuentaId, Arg.Any<CancellationToken>());
        });
    }

    [Theory]
    [InlineData(1000.0, 400, 600.0, false)]
    [InlineData(1000.0, 400, 600.01, true)]
    [InlineData(0.0, 0, 0.01, true)]
    [InlineData(null, 400, 999999.0, false)]
    public async Task La_deuda_de_la_cuenta_mas_la_compra_llega_justo_al_limite_pero_no_lo_pasa(double? limite, int deuda, double compra, bool pasa)
    {
        LaCuentaEs(Detalle(CuentaId, limite: (decimal?)limite, deuda: deuda));

        (await ErroresAsync((decimal)compra)).Select(e => e.Code).ShouldBe(pasa ? ["CCT_LIMITE_SUPERADO"] : []);
    }

    [Fact]
    public async Task El_error_dice_por_cuanto_se_pasa_y_cuanto_hay_disponible()
    {
        LaCuentaEs(Detalle(CuentaId, limite: 100_000m, deuda: 10_000m));
        (await ErroresAsync(110_000m)).Single().Message.ShouldBe("La compra pasa el límite de crédito por $20.000,00. Disponible: $90.000,00.");

        // Con el límite bajado por debajo de lo que ya se debía, no hay un disponible negativo.
        LaCuentaEs(Detalle(CuentaId, limite: 5_000m, deuda: 10_000m));
        (await ErroresAsync(1_000m)).Single().Message.ShouldBe("La compra pasa el límite de crédito por $6.000,00. Disponible: $0,00.");
    }

    [Fact]
    public async Task Compra_el_titular_o_un_autorizado_habilitado()
    {
        (await ErroresAsync(cliente: OtroCliente)).ShouldBe([Errors.CuentasCorrientes.CompradorNoAutorizado]);

        _referencias.EsAutorizadoHabilitadoAsync(CuentaId, OtroCliente, Arg.Any<CancellationToken>()).Returns(true);
        (await ErroresAsync(cliente: OtroCliente)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Los_errores_se_juntan_y_a_quien_no_puede_usarla_no_se_le_dice_el_disponible()
    {
        LaCuentaEs(Detalle(CuentaId, limite: 1m, activo: false));

        (await ErroresAsync(cliente: OtroCliente, moneda: 2)).Select(e => e.Code)
            .ShouldBe(["CCT_CUENTA_INACTIVA", "CCT_CUENTA_DE_OTRA_MONEDA", "CCT_COMPRADOR_NO_AUTORIZADO"]);
    }

    [Fact]
    public async Task Una_cuenta_que_no_existe_es_un_dato_invalido_y_no_un_404()
    {
        _cuentas.GetDetalleAsync(CuentaId, Arg.Any<CancellationToken>())
            .Returns(Result<CuentaCorrienteDetalle>.Failure(Errors.CuentasCorrientes.NoEncontrada));

        var error = (await ErroresAsync()).Single();
        (error.Code, error.Type).ShouldBe(("CCT_REFERENCIA_INEXISTENTE", ErrorType.Validation));
    }

    [Theory]
    [InlineData(1000.0, 400, 600.0)]
    [InlineData(300.0, 400, 0.0)]
    [InlineData(null, 400, null)]
    public void El_disponible_nunca_es_negativo_y_sin_limite_no_hay(double? limite, int deuda, double? disponible) =>
        ReglasLimiteCredito.Disponible((decimal?)limite, deuda).ShouldBe((decimal?)disponible);
}
