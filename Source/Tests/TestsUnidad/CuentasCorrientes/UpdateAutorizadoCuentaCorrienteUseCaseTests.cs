using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;
using BizCuentasCorrientes.UseCases;
using NSubstitute;
using static TestsUnidad.CuentasCorrientes.DatosCuentaCorriente;

namespace TestsUnidad.CuentasCorrientes;

public class UpdateAutorizadoCuentaCorrienteUseCaseTests
{
    private const int CuentaId = 55;
    private const int Id = 80;

    private static readonly byte[] VersionNueva = [0, 0, 0, 0, 0, 0, 0, 2];

    private readonly IAutorizadoCuentaCorrienteRepository _autorizados = Substitute.For<IAutorizadoCuentaCorrienteRepository>();
    private readonly UpdateAutorizadoCuentaCorrienteUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public UpdateAutorizadoCuentaCorrienteUseCaseTests()
    {
        _casoDeUso = new UpdateAutorizadoCuentaCorrienteUseCase(_autorizados);

        // Primera lectura: el estado que vio la UI. Segunda: el estado nuevo, con otra versión.
        _autorizados.GetDetalleAsync(CuentaId, Id, Arg.Any<CancellationToken>()).Returns(
            Result<AutorizadoDetalle>.Success(Autorizado(Id, CuentaId, 20)),
            Result<AutorizadoDetalle>.Success(Autorizado(Id, CuentaId, 20, VersionNueva)));
        _autorizados.UpdateAsync(Arg.Any<int>(), Arg.Any<ClienteCuentaCorrienteAutorizado>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
    }

    private static ModificacionAutorizadoCommand Modificacion(int userId = UsuarioValido, byte[]? version = null, bool activo = false) =>
        new(userId, CuentaId, Id, version ?? VersionVista, Observaciones: "no paga", Activo: activo);

    [Fact]
    public async Task Sin_usuario_devuelve_usuario_requerido()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(userId: 0), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.UsuarioRequerido]);
        _autorizados.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Sin_version_devuelve_version_requerida()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(version: []), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.VersionRequerida]);
        _autorizados.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Autorizado_inexistente_en_la_cuenta_devuelve_404_sin_modificar()
    {
        _autorizados.GetDetalleAsync(CuentaId, Id, Arg.Any<CancellationToken>())
            .Returns(Result<AutorizadoDetalle>.Failure(Errors.CuentasCorrientes.AutorizadoNoEncontrado));

        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.AutorizadoNoEncontrado]);
        await _autorizados.DidNotReceive().UpdateAsync(
            Arg.Any<int>(), Arg.Any<ClienteCuentaCorrienteAutorizado>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Suspenderlo_manda_lo_editable_con_la_version_de_la_UI_y_devuelve_la_version_nueva()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(activo: false), _ct);

        resultado.IsSuccess.ShouldBeTrue();
        resultado.Value!.RowVersion.ShouldBe(VersionNueva);
        await _autorizados.Received(1).UpdateAsync(UsuarioValido,
            Arg.Is<ClienteCuentaCorrienteAutorizado>(a => a.Id == Id && !a.Activo
                && a.Observaciones == "no paga" && a.RowVersion == VersionVista),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_otro_usuario_lo_modifico_propaga_el_conflicto()
    {
        _autorizados.UpdateAsync(Arg.Any<int>(), Arg.Any<ClienteCuentaCorrienteAutorizado>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Generales.RegistroModificado));

        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.RegistroModificado]);
    }
}
