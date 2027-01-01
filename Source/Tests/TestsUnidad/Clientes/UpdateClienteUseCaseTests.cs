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

public class UpdateClienteUseCaseTests
{
    private const int ClienteId = 1;

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IClienteRepository _clientes = Substitute.For<IClienteRepository>();
    private readonly IReferenciasCliente _referencias = Substitute.For<IReferenciasCliente>();
    private readonly IClienteCuentaCorrienteRepository _cuentas = Substitute.For<IClienteCuentaCorrienteRepository>();
    private readonly UpdateClienteUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public UpdateClienteUseCaseTests()
    {
        _casoDeUso = new UpdateClienteUseCase(_unitOfWork, _clientes, _referencias, _cuentas);

        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>())
            .Returns(llamada => llamada.Arg<Func<CancellationToken, Task<Result>>>()(llamada.Arg<CancellationToken>()));
        _clientes.GetDetalleAsync(ClienteId, Arg.Any<CancellationToken>())
            .Returns(Result<ClienteDetalle>.Success(new ClienteDetalle(
                Cliente(ClienteId), [Direccion(id: 10)], [], [new ClienteCuentaCorriente { Id = 30 }])));
        _referencias.ObtenerTiposContactoAsync(Arg.Any<IEnumerable<int>>(), Arg.Any<CancellationToken>())
            .Returns([.. TiposContacto.Values]);
        _referencias.BuscarInexistentesAsync(Arg.Any<int>(), Arg.Any<IReadOnlyList<ClienteDireccion>>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns([]);
        _clientes.UpdateAsync(Arg.Any<int>(), Arg.Any<Cliente>(), Arg.Any<IReadOnlyList<ClienteDireccion>>(),
                Arg.Any<IReadOnlyList<ClienteContacto>>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _cuentas.UpdateAsync(Arg.Any<int>(), Arg.Any<IReadOnlyList<ClienteCuentaCorriente>>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
    }

    private static ModificacionClienteCommand Modificacion(
        int userId = UsuarioValido, Cliente? cliente = null, int direccionId = 10, params CuentaCorrienteModificacion[] cuentas) =>
        new(userId, cliente ?? Cliente(ClienteId), [Direccion(id: direccionId)], [], cuentas);

    private static CuentaCorrienteModificacion Cuenta(byte[]? version = null) => new(30, version ?? VersionVista, 500m, null, true);

    [Fact]
    public async Task Sin_usuario_devuelve_usuario_requerido() =>
        (await _casoDeUso.ExecuteAsync(Modificacion(userId: 0), _ct)).Errors.Select(e => e.Code).ShouldBe(["CLI_USUARIO_REQUERIDO"]);

    [Fact]
    public async Task Sin_version_del_cliente_o_de_alguna_cuenta_devuelve_version_requerida()
    {
        var sinVersionCliente = Cliente(ClienteId);
        sinVersionCliente.RowVersion = [];

        (await _casoDeUso.ExecuteAsync(Modificacion(cliente: sinVersionCliente), _ct)).Errors.ShouldBe([Errors.Generales.VersionRequerida]);
        (await _casoDeUso.ExecuteAsync(Modificacion(cuentas: Cuenta(version: [])), _ct)).Errors.ShouldBe([Errors.Generales.VersionRequerida]);
        _clientes.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Cliente_inexistente_devuelve_404()
    {
        _clientes.GetDetalleAsync(ClienteId, Arg.Any<CancellationToken>()).Returns(Result<ClienteDetalle>.Failure(Errors.Clientes.NoEncontrado));

        (await _casoDeUso.ExecuteAsync(Modificacion(), _ct)).Errors.ShouldBe([Errors.Clientes.NoEncontrado]);
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Una_direccion_de_otro_cliente_devuelve_fila_invalida_y_no_escribe()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(direccionId: 99), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(["CLI_FILA_INVALIDA"]);
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Los_duplicados_se_buscan_excluyendo_al_propio_cliente()
    {
        await _casoDeUso.ExecuteAsync(Modificacion(), _ct);

        await _referencias.Received(1).ExisteCuitAsync("20123456786", false, ClienteId, Arg.Any<CancellationToken>());
        await _referencias.Received(1).ExisteCodigoAsync("C01", ClienteId, Arg.Any<CancellationToken>());
    }

    /// <summary>marca null = no se mandó: queda como estaba.</summary>
    [Theory]
    [InlineData(true, null, true, true, true)]
    [InlineData(true, false, true, true, false)]
    [InlineData(true, null, false, true, false)]
    [InlineData(true, false, false, false, true)]
    [InlineData(false, null, false, true, true)]
    public async Task El_consumidor_final_de_una_sucursal_no_se_desmarca_ni_se_desactiva(
        bool era, bool? marca, bool activo, bool deUnaSucursal, bool guarda)
    {
        var actual = Cliente(ClienteId);
        actual.EsConsumidorFinal = era;
        _clientes.GetDetalleAsync(ClienteId, Arg.Any<CancellationToken>())
            .Returns(Result<ClienteDetalle>.Success(new ClienteDetalle(actual, [Direccion(id: 10)], [], [])));
        _referencias.GetCodigoCategoriaIvaAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns("CF");
        _referencias.EsConsumidorFinalDeSucursalAsync(ClienteId, Arg.Any<CancellationToken>()).Returns(deUnaSucursal);
        var pedido = Cliente(ClienteId);
        pedido.Activo = activo;

        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(cliente: pedido) with { EsConsumidorFinal = marca }, _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(guarda ? [] : ["CLI_CONSUMIDOR_FINAL_DE_SUCURSAL"]);
        _unitOfWork.ReceivedCalls().Count().ShouldBe(guarda ? 1 : 0);
    }

    [Fact]
    public async Task Modifica_las_cuentas_con_su_version_y_devuelve_el_detalle_releido()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(cuentas: Cuenta()), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        await _cuentas.Received(1).UpdateAsync(UsuarioValido, Arg.Is<IReadOnlyList<ClienteCuentaCorriente>>(l =>
            l.Count == 1 && l[0].Id == 30 && l[0].ClienteId == ClienteId && l[0].LimiteCredito == 500m && l[0].RowVersion == VersionVista),
            Arg.Any<CancellationToken>());
        // Una lectura para validar pertenencia y otra para devolver el RowVersion nuevo.
        await _clientes.Received(2).GetDetalleAsync(ClienteId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_otro_usuario_modifico_el_cliente_no_toca_las_cuentas()
    {
        _clientes.UpdateAsync(Arg.Any<int>(), Arg.Any<Cliente>(), Arg.Any<IReadOnlyList<ClienteDireccion>>(),
                Arg.Any<IReadOnlyList<ClienteContacto>>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Generales.RegistroModificado));

        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(cuentas: Cuenta()), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.RegistroModificado]);
        await _cuentas.DidNotReceive().UpdateAsync(
            Arg.Any<int>(), Arg.Any<IReadOnlyList<ClienteCuentaCorriente>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Con_cuentas_las_bloquea_antes_de_escribir_el_cliente_y_sin_cuentas_no_bloquea_nada()
    {
        await _casoDeUso.ExecuteAsync(Modificacion(cuentas: Cuenta()), _ct);

        // El mismo orden que una venta a cuenta corriente: al revés, las dos se esperarían para siempre.
        Received.InOrder(() =>
        {
            _cuentas.BloquearDeClienteAsync(ClienteId, Arg.Any<CancellationToken>());
            _clientes.UpdateAsync(Arg.Any<int>(), Arg.Any<Cliente>(), Arg.Any<IReadOnlyList<ClienteDireccion>>(),
                Arg.Any<IReadOnlyList<ClienteContacto>>(), Arg.Any<CancellationToken>());
        });

        _cuentas.ClearReceivedCalls();
        await _casoDeUso.ExecuteAsync(Modificacion(), _ct);
        _cuentas.ReceivedCalls().ShouldBeEmpty();
    }
}
