using BizClientes.Commands;
using BizClientes.Entities;
using BizClientes.Interfaces;
using BizClientes.QueryResults;
using BizClientes.UseCases;
using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;
using NSubstitute;
using static TestsUnidad.Clientes.DatosCliente;

namespace TestsUnidad.Clientes;

public class AddClienteUseCaseTests
{
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IClienteRepository _clientes = Substitute.For<IClienteRepository>();
    private readonly IReferenciasCliente _referencias = Substitute.For<IReferenciasCliente>();
    private readonly IClienteCuentaCorrienteRepository _cuentas = Substitute.For<IClienteCuentaCorrienteRepository>();
    private readonly AddClienteUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public AddClienteUseCaseTests()
    {
        _casoDeUso = new AddClienteUseCase(_unitOfWork, _clientes, _referencias, _cuentas);

        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result<Cliente>>>>(), Arg.Any<CancellationToken>())
            .Returns(llamada => llamada.Arg<Func<CancellationToken, Task<Result<Cliente>>>>()(llamada.Arg<CancellationToken>()));
        _referencias.ObtenerTiposContactoAsync(Arg.Any<IEnumerable<int>>(), Arg.Any<CancellationToken>())
            .Returns([.. TiposContacto.Values]);
        _referencias.BuscarInexistentesAsync(Arg.Any<int>(), Arg.Any<IReadOnlyList<ClienteDireccion>>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns([]);
        _clientes.AddAsync(Arg.Any<int>(), Arg.Any<Cliente>(), Arg.Any<IReadOnlyList<ClienteDireccion>>(),
                Arg.Any<IReadOnlyList<ClienteContacto>>(), Arg.Any<CancellationToken>())
            .Returns(llamada => Result<Cliente>.Success(llamada.Arg<Cliente>()));
    }

    private static AltaClienteCommand Alta(int userId = UsuarioValido, CuentaCorrienteAlta? cuenta = null) =>
        new(userId, Cliente(), [Direccion()], [Contacto(TipoMail, "A@Mail.com")], cuenta);

    [Fact]
    public async Task Sin_usuario_devuelve_usuario_requerido_y_no_consulta_nada()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Alta(userId: 0), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(["CLI_USUARIO_REQUERIDO"]);
        _referencias.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Normaliza_codigo_y_CUIT_antes_de_buscar_duplicados()
    {
        await _casoDeUso.ExecuteAsync(Alta(), _ct);

        await _referencias.Received(1).ExisteCuitAsync("20123456786", false, null, Arg.Any<CancellationToken>());
        await _referencias.Received(1).ExisteCodigoAsync("C01", null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Acumula_duplicados_y_referencias_inexistentes_y_no_escribe()
    {
        _referencias.ExisteCuitAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<int?>(), Arg.Any<CancellationToken>()).Returns(true);
        _referencias.ExisteCodigoAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>()).Returns(true);
        _referencias.BuscarInexistentesAsync(Arg.Any<int>(), Arg.Any<IReadOnlyList<ClienteDireccion>>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns([new ReferenciaInexistente("la categoría de IVA", 1)]);

        var resultado = await _casoDeUso.ExecuteAsync(Alta(), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(["CLI_CUIT_DUPLICADO", "CLI_CODIGO_DUPLICADO", "CLI_REFERENCIA_INEXISTENTE"]);
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Alta_sin_cuenta_corriente_solo_inserta_el_cliente()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Alta(), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        _cuentas.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Alta_con_cuenta_corriente_la_crea_activa_para_el_cliente_nuevo_en_la_misma_transaccion()
    {
        _clientes.AddAsync(Arg.Any<int>(), Arg.Any<Cliente>(), Arg.Any<IReadOnlyList<ClienteDireccion>>(),
                Arg.Any<IReadOnlyList<ClienteContacto>>(), Arg.Any<CancellationToken>())
            .Returns(Result<Cliente>.Success(new Cliente { Id = 42 }));
        _cuentas.AddAsync(Arg.Any<int>(), Arg.Any<ClienteCuentaCorriente>(), Arg.Any<CancellationToken>())
            .Returns(Result<ClienteCuentaCorriente>.Success(new ClienteCuentaCorriente()));

        var resultado = await _casoDeUso.ExecuteAsync(Alta(cuenta: new CuentaCorrienteAlta(3, 1000m, "obs")), _ct);

        resultado.Value!.Id.ShouldBe(42);
        await _unitOfWork.Received(1).ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task<Result<Cliente>>>>(), Arg.Any<CancellationToken>());
        await _cuentas.Received(1).AddAsync(UsuarioValido, Arg.Is<ClienteCuentaCorriente>(c =>
            c.ClienteId == 42 && c.MonedaId == 3 && c.LimiteCredito == 1000m && c.Observaciones == "obs" && c.Activo),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_falla_la_cuenta_corriente_devuelve_su_error_para_que_se_deshaga_el_alta()
    {
        _cuentas.AddAsync(Arg.Any<int>(), Arg.Any<ClienteCuentaCorriente>(), Arg.Any<CancellationToken>())
            .Returns(Result<ClienteCuentaCorriente>.Failure(Errors.CuentasCorrientes.CuentaDuplicada));

        var resultado = await _casoDeUso.ExecuteAsync(Alta(cuenta: new CuentaCorrienteAlta(3, null, null)), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.CuentaDuplicada]);
    }
}
