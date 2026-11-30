using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;
using BizCuentasCorrientes.UseCases;
using NSubstitute;
using static TestsUnidad.CuentasCorrientes.DatosCuentaCorriente;

namespace TestsUnidad.CuentasCorrientes;

public class UpdateCuentaCorrienteUseCaseTests
{
    private readonly IClienteCuentaCorrienteRepository _repositorio = Substitute.For<IClienteCuentaCorrienteRepository>();
    private readonly UpdateCuentaCorrienteUseCase _casoDeUso;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public UpdateCuentaCorrienteUseCaseTests() => _casoDeUso = new UpdateCuentaCorrienteUseCase(_repositorio);

    private static ModificacionCuentaCorrienteCommand Modificacion(int userId = UsuarioValido, byte[]? version = null) =>
        new(userId, Id: 55, RowVersion: version ?? VersionVista, LimiteCredito: 5000m, Observaciones: "editada", Activo: false);

    [Fact]
    public async Task Sin_usuario_devuelve_usuario_requerido()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(userId: 0), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.UsuarioRequerido]);
        _repositorio.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Sin_version_devuelve_version_requerida()
    {
        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(version: []), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.VersionRequerida]);
        _repositorio.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Cuenta_inexistente_devuelve_404_sin_intentar_modificar()
    {
        _repositorio.GetDetalleAsync(55, Arg.Any<CancellationToken>())
            .Returns(Result<CuentaCorrienteDetalle>.Failure(Errors.CuentasCorrientes.NoEncontrada));

        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(), _ct);

        resultado.Errors.ShouldBe([Errors.CuentasCorrientes.NoEncontrada]);
        await _repositorio.DidNotReceive().UpdateAsync(
            Arg.Any<int>(), Arg.Any<IReadOnlyList<ClienteCuentaCorriente>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Modificacion_valida_manda_solo_lo_editable_con_la_version_y_devuelve_el_estado_nuevo()
    {
        byte[] versionNueva = [0, 0, 0, 0, 0, 0, 0, 2];
        _repositorio.GetDetalleAsync(55, Arg.Any<CancellationToken>()).Returns(
            Result<CuentaCorrienteDetalle>.Success(Detalle(55)),
            Result<CuentaCorrienteDetalle>.Success(Detalle(55, versionNueva)));
        _repositorio.UpdateAsync(UsuarioValido, Arg.Any<IReadOnlyList<ClienteCuentaCorriente>>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(), _ct);

        resultado.Value!.RowVersion.ShouldBe(versionNueva);
        // Titular y moneda no viajan: el repositorio no los puede cambiar aunque quisiera.
        await _repositorio.Received(1).UpdateAsync(UsuarioValido, Arg.Is<IReadOnlyList<ClienteCuentaCorriente>>(l =>
            l.Count == 1 && l[0].Id == 55 && l[0].LimiteCredito == 5000m && l[0].Observaciones == "editada"
            && !l[0].Activo && l[0].RowVersion == VersionVista && l[0].ClienteId == 0 && l[0].MonedaId == 0),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_otro_usuario_la_modifico_propaga_el_conflicto()
    {
        _repositorio.GetDetalleAsync(55, Arg.Any<CancellationToken>()).Returns(Result<CuentaCorrienteDetalle>.Success(Detalle(55)));
        _repositorio.UpdateAsync(Arg.Any<int>(), Arg.Any<IReadOnlyList<ClienteCuentaCorriente>>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Generales.RegistroModificado));

        var resultado = await _casoDeUso.ExecuteAsync(Modificacion(), _ct);

        resultado.Errors.ShouldBe([Errors.Generales.RegistroModificado]);
    }
}
