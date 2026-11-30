using BizCore.Interfaces;
using BizCore.Results;
using BizEnvases.Domain;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using BizEnvases.UseCases;
using NSubstitute;

namespace TestsUnidad.Envases;

public class AddMovimientoEnvaseKardexUseCaseTests
{
    private const int Usuario = 7;

    private readonly IEnvaseKardexRepository _kardex = Substitute.For<IEnvaseKardexRepository>();
    private readonly IReadOnlyRepository<EnvaseKardexTipoMov, string> _tipos = Substitute.For<IReadOnlyRepository<EnvaseKardexTipoMov, string>>();
    private readonly IReferenciasEnvase _referencias = Substitute.For<IReferenciasEnvase>();
    private readonly AddMovimientoEnvaseKardexUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public AddMovimientoEnvaseKardexUseCaseTests()
    {
        _casoDeUso = new AddMovimientoEnvaseKardexUseCase(_kardex, _tipos, _referencias);
        _referencias.BuscarInexistentesAsync(Arg.Any<IReadOnlyList<EnvaseKardex>>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<ReferenciaInexistente>());
        _tipos.GetAllAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new EnvaseKardexTipoMov { Id = "ING", Descripcion = "Ingreso", Impacto = ImpactoMovimiento.Suma },
            new EnvaseKardexTipoMov { Id = "MAL", Descripcion = "Mal cargado", Impacto = "X" }
        ]);
    }

    private static EnvaseKardex Movimiento(string tipo = "ING") => new() { TipoMovimientoId = tipo, EnvaseId = 1, SucursalId = 1, Cantidad = 4 };

    private void Registro(ResultadoRegistroKardex resultado) =>
        _kardex.RegistrarMovimientosAsync(Arg.Any<int>(), Arg.Any<IReadOnlyList<EnvaseKardex>>(), Arg.Any<IReadOnlyList<DeltaStock>>(),
            Arg.Any<IReadOnlyList<DeltaSaldo>>(), Arg.Any<CancellationToken>()).Returns(resultado);

    [Fact]
    public async Task Un_elemento_nulo_en_la_lista_devuelve_argumento_invalido()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Usuario, [Movimiento(), null!], _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(["GEN_ARGUMENTO_INVALIDO"]);
        _kardex.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("NOEXISTE")]
    [InlineData("MAL")]
    public async Task Un_tipo_inexistente_o_con_impacto_invalido_corta_todo_el_lote(string tipo)
    {
        var resultado = await _casoDeUso.ExecuteAsync(Usuario, [Movimiento(), Movimiento(tipo)], _ct);

        resultado.Errors.ShouldBe([Errors.Envases.TipoMovimientoImpactoInvalido]);
        _kardex.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Referencias_inexistentes_y_tipo_invalido_se_informan_juntos_sin_registrar_nada()
    {
        _referencias.BuscarInexistentesAsync(Arg.Any<IReadOnlyList<EnvaseKardex>>(), Arg.Any<CancellationToken>())
            .Returns([new ReferenciaInexistente("el envase", 1), new ReferenciaInexistente("la sucursal", 1)]);

        var resultado = await _casoDeUso.ExecuteAsync(Usuario, [Movimiento("NOEXISTE")], _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(
            ["ENV_REFERENCIA_INEXISTENTE", "ENV_REFERENCIA_INEXISTENTE", "ENV_TIPO_MOV_IMPACTO_INVALIDO"]);
        _kardex.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Un_ajuste_con_cliente_0_se_guarda_sin_cliente_y_no_toca_saldos()
    {
        Registro(ResultadoRegistroKardex.Registrado);
        var ajuste = Movimiento();
        ajuste.ClienteId = 0;

        var resultado = await _casoDeUso.ExecuteAsync(Usuario, [ajuste], _ct);

        resultado.IsSuccess.ShouldBeTrue();
        await _kardex.Received(1).RegistrarMovimientosAsync(Usuario,
            Arg.Is<IReadOnlyList<EnvaseKardex>>(l => l.Single().ClienteId == null),
            Arg.Any<IReadOnlyList<DeltaStock>>(), Arg.Is<IReadOnlyList<DeltaSaldo>>(d => d.Count == 0), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Registra_el_lote_con_los_deltas_calculados()
    {
        Registro(ResultadoRegistroKardex.Registrado);

        var resultado = await _casoDeUso.ExecuteAsync(Usuario, [Movimiento(), Movimiento()], _ct);

        resultado.IsSuccess.ShouldBeTrue();
        await _kardex.Received(1).RegistrarMovimientosAsync(Usuario, Arg.Is<IReadOnlyList<EnvaseKardex>>(l => l.Count == 2),
            Arg.Is<IReadOnlyList<DeltaStock>>(d => d.Single() == new DeltaStock(1, 1, 8)),
            Arg.Is<IReadOnlyList<DeltaSaldo>>(d => d.Count == 0), Arg.Any<CancellationToken>());
    }

    public static TheoryData<ResultadoRegistroKardex, string> Rechazos => new()
    {
        { ResultadoRegistroKardex.StockNegativo, "ENV_STOCK_NEGATIVO" },
        { ResultadoRegistroKardex.StockInsuficiente, "ENV_STOCK_INSUFICIENTE" },
        { ResultadoRegistroKardex.SaldoClienteAFavor, "ENV_SALDO_A_FAVOR" },
        { ResultadoRegistroKardex.ClienteNoAdeuda, "ENV_CLIENTE_NO_ADEUDA" }
    };

    [Theory]
    [MemberData(nameof(Rechazos))]
    public async Task Traduce_lo_que_informa_el_repositorio_a_su_error_de_negocio(ResultadoRegistroKardex informado, string codigo)
    {
        Registro(informado);

        var resultado = await _casoDeUso.ExecuteAsync(Usuario, [Movimiento()], _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe([codigo]);
    }
}
