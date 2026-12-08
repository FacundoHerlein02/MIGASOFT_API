using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;
using BizSeguridad.UseCases;
using NSubstitute;

namespace TestsUnidad.Seguridad;

/// <summary>
/// Renovación (rotación estricta del refresh token, sin ventana de gracia) y logout: un token ya usado revoca la sesión
/// entera, y renovar nunca estira el tope de la sesión.
/// </summary>
public class RenovacionSesionUseCaseTests
{
    private const int UsuarioId = 10;
    private const string Ip = "10.0.0.5";
    private const string Refresh = "refresh-que-llega";
    private const string ClienteApp = "MIGASOFT.App 1.0";
    private static readonly Guid SesionId = Guid.NewGuid();
    private static readonly DateTime Tope = new(2026, 12, 7, 20, 0, 0, DateTimeKind.Utc);

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ISesionRepository _sesiones = Substitute.For<ISesionRepository>();
    private readonly IEventoSeguridadRepository _eventos = Substitute.For<IEventoSeguridadRepository>();
    private readonly IEmisorTokens _emisor = Substitute.For<IEmisorTokens>();
    private readonly AddRenovacionSesionUseCase _renovacion;
    private readonly DeleteSesionUseCase _cierre;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public RenovacionSesionUseCaseTests()
    {
        _renovacion = new AddRenovacionSesionUseCase(_sesiones, _eventos, _emisor);
        _cierre = new DeleteSesionUseCase(_unitOfWork, _sesiones, _eventos);

        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>())
            .Returns(l => l.Arg<Func<CancellationToken, Task<Result>>>()(l.Arg<CancellationToken>()));
        _sesiones.GetVigenteAsync(SesionId, Arg.Any<CancellationToken>())
            .Returns(new SesionVigente(SesionId, UsuarioId, "ana", "Ana", "Pérez", Guid.Empty, false, Tope, ["VENTAS_VER"]));
        _sesiones.RotarAsync(Arg.Any<RotacionSesionCommand>(), Arg.Any<CancellationToken>()).Returns(true);
        _emisor.Emitir(Arg.Any<SesionVigente>()).Returns(new TokenAcceso("jwt", Tope));
    }

    private void Llega(bool usado = false) =>
        _sesiones.GetDatosRenovacionAsync(Arg.Is<byte[]>(h => h.SequenceEqual(TokenRefresco.Hashear(Refresh))), Arg.Any<CancellationToken>())
            .Returns(new DatosRenovacion(SesionId, UsuarioId, usado, ClienteApp));

    private Task<Result<SesionIniciada>> RenovarAsync() => _renovacion.ExecuteAsync(new RenovacionCommand(Refresh, Ip), _ct);

    private Task ReusoRegistradoAsync() => Task.WhenAll(
        _sesiones.Received(1).RevocarAsync(SesionId, MotivosRevocacion.Reuso, Arg.Any<CancellationToken>()),
        _eventos.Received(1).RegistrarAsync(Arg.Is<EventoSeguridad>(e => e.UsuarioId == UsuarioId
            && e.Tipo == TiposEventoSeguridad.ReusoToken && e.Ip == Ip && e.ActorUserId == null), Arg.Any<CancellationToken>()));

    [Fact]
    public async Task Rota_el_refresh_en_la_misma_sesion_sin_estirar_el_tope()
    {
        Llega();

        var resultado = await RenovarAsync();

        resultado.IsSuccess.ShouldBeTrue();
        var renovada = resultado.Value!;
        renovada.AccessToken.ShouldBe("jwt");
        renovada.RefreshToken.ShouldNotBe(Refresh);
        renovada.Sesion.Permisos.ShouldBe(["VENTAS_VER"]);
        await _sesiones.Received(1).RotarAsync(Arg.Is<RotacionSesionCommand>(r =>
            r.UsuarioId == UsuarioId && r.SesionId == SesionId && r.ExpiraUtc == Tope && r.Ip == Ip && r.Cliente == ClienteApp
            && r.RefreshTokenHashAnterior.SequenceEqual(TokenRefresco.Hashear(Refresh))
            && r.RefreshTokenHashNuevo.SequenceEqual(TokenRefresco.Hashear(renovada.RefreshToken))), Arg.Any<CancellationToken>());
        await _eventos.DidNotReceiveWithAnyArgs().RegistrarAsync(default!, _ct);
    }

    [Fact]
    public async Task Un_token_inexistente_no_renueva_ni_revoca_nada()
    {
        (await RenovarAsync()).FirstError.ShouldBe(Errors.Seguridad.SesionInvalida);

        await _sesiones.DidNotReceiveWithAnyArgs().RotarAsync(default!, _ct);
        await _sesiones.DidNotReceiveWithAnyArgs().RevocarAsync(default, default!, _ct);
        await _eventos.DidNotReceiveWithAnyArgs().RegistrarAsync(default!, _ct);
    }

    [Fact]
    public async Task Un_token_ya_usado_revoca_la_sesion_entera_y_lo_registra()
    {
        Llega(usado: true);

        (await RenovarAsync()).FirstError.ShouldBe(Errors.Seguridad.SesionInvalida);

        await ReusoRegistradoAsync();
        await _sesiones.DidNotReceiveWithAnyArgs().RotarAsync(default!, _ct);
    }

    [Fact]
    public async Task Una_sesion_cerrada_vencida_o_de_un_usuario_inactivo_no_se_renueva()
    {
        Llega();
        _sesiones.GetVigenteAsync(SesionId, Arg.Any<CancellationToken>()).Returns((SesionVigente?)null);

        (await RenovarAsync()).FirstError.ShouldBe(Errors.Seguridad.SesionInvalida);

        await _sesiones.DidNotReceiveWithAnyArgs().RotarAsync(default!, _ct);
        await _sesiones.DidNotReceiveWithAnyArgs().RevocarAsync(default, default!, _ct);
    }

    [Fact]
    public async Task Si_otra_renovacion_uso_el_token_primero_es_un_reuso()
    {
        // La primera lectura lo ve sin usar; cuando quiere rotarlo, otra renovación ya lo usó.
        _sesiones.GetDatosRenovacionAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(new DatosRenovacion(SesionId, UsuarioId, false, ClienteApp), new DatosRenovacion(SesionId, UsuarioId, true, ClienteApp));
        _sesiones.RotarAsync(Arg.Any<RotacionSesionCommand>(), Arg.Any<CancellationToken>()).Returns(false);

        (await RenovarAsync()).FirstError.ShouldBe(Errors.Seguridad.SesionInvalida);

        await ReusoRegistradoAsync();
        _emisor.DidNotReceiveWithAnyArgs().Emitir(default!);
    }

    [Fact]
    public async Task Si_la_sesion_se_cerro_mientras_renovaba_no_es_un_reuso()
    {
        Llega();
        _sesiones.RotarAsync(Arg.Any<RotacionSesionCommand>(), Arg.Any<CancellationToken>()).Returns(false);

        (await RenovarAsync()).FirstError.ShouldBe(Errors.Seguridad.SesionInvalida);

        await _sesiones.DidNotReceiveWithAnyArgs().RevocarAsync(default, default!, _ct);
        await _eventos.DidNotReceiveWithAnyArgs().RegistrarAsync(default!, _ct);
    }

    [Fact]
    public async Task El_logout_revoca_solo_su_sesion_y_lo_registra()
    {
        (await _cierre.ExecuteAsync(SesionId, UsuarioId, Ip, _ct)).IsSuccess.ShouldBeTrue();

        await _sesiones.Received(1).RevocarAsync(SesionId, MotivosRevocacion.Logout, Arg.Any<CancellationToken>());
        await _eventos.Received(1).RegistrarAsync(Arg.Is<EventoSeguridad>(e => e.UsuarioId == UsuarioId
            && e.Tipo == TiposEventoSeguridad.Logout && e.Ip == Ip && e.ActorUserId == null), Arg.Any<CancellationToken>());
    }
}
