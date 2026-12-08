using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;
using BizSeguridad.UseCases;
using NSubstitute;
using TestsUnidad.Core;

namespace TestsUnidad.Seguridad;

/// <summary>
/// Cambio de la propia clave (política, clave actual, igual a la actual, bloqueo), reseteo por un administrador y
/// cierre de todas las sesiones de un usuario.
/// </summary>
public class ClaveUseCaseTests
{
    private const int UsuarioId = 10;
    private const int AdminId = 5;
    private const string Hash = "hash-guardado";
    private const string Actual = "harina leudante 0000";
    private const string Nueva = "pan de campo con semillas";
    private const string Ip = "10.0.0.5";
    private static readonly Guid SesionId = Guid.NewGuid();
    private static readonly Guid Stamp = Guid.NewGuid();
    private static readonly DateTime Ahora = new(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);
    private static readonly ParametrosIngreso Parametros = new(5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(12));

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ISesionRepository _sesiones = Substitute.For<ISesionRepository>();
    private readonly IUsuarioRepository _usuarios = Substitute.For<IUsuarioRepository>();
    private readonly IEventoSeguridadRepository _eventos = Substitute.For<IEventoSeguridadRepository>();
    private readonly IHasherClaves _hasher = Substitute.For<IHasherClaves>();
    private readonly IEmisorTokens _emisor = Substitute.For<IEmisorTokens>();
    private readonly IBloqueoSeguridad _bloqueo = Substitute.For<IBloqueoSeguridad>();
    private readonly UpdateClaveUseCase _cambio;
    private readonly AddReseteoClaveUseCase _reseteo;
    private readonly DeleteSesionesUsuarioUseCase _cierre;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public ClaveUseCaseTests()
    {
        _cambio = new UpdateClaveUseCase(_unitOfWork, _sesiones, _usuarios, _eventos, _hasher, _emisor, _bloqueo, Parametros,
            new RelojFijo(new DateTimeOffset(Ahora)));
        _reseteo = new AddReseteoClaveUseCase(_unitOfWork, _usuarios, _eventos, _hasher, _bloqueo);
        _cierre = new DeleteSesionesUsuarioUseCase(_unitOfWork, _usuarios, _eventos, _bloqueo);

        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>())
            .Returns(l => l.Arg<Func<CancellationToken, Task<Result>>>()(l.Arg<CancellationToken>()));
        _hasher.Verificar(Arg.Any<string>(), Arg.Any<string>()).Returns(ResultadoVerificacionClave.Incorrecta);
        _hasher.Verificar(Hash, Actual).Returns(ResultadoVerificacionClave.Correcta);
        _hasher.Hashear(Arg.Any<string>()).Returns(l => $"hash({l.Arg<string>()})");
        _sesiones.GetDatosIngresoAsync("ana", Arg.Any<CancellationToken>()).Returns(new DatosIngreso(UsuarioId, Hash, true, null, Stamp));
        _sesiones.GetVigenteAsync(SesionId, Arg.Any<CancellationToken>())
            .Returns(new SesionVigente(SesionId, UsuarioId, "ana", "Ana", "Pérez", Guid.NewGuid(), false, Ahora.AddHours(12), []));
        _emisor.Emitir(Arg.Any<SesionVigente>()).Returns(new TokenAcceso("jwt-nuevo", Ahora.AddMinutes(15)));
        _usuarios.GuardarClaveAsync(Arg.Any<GuardadoClaveCommand>(), Arg.Any<CancellationToken>()).Returns(true);
        Existe(UsuarioId);
    }

    private void Existe(int id, bool esSistema = false) =>
        _usuarios.GetDetalleAsync(id, Arg.Any<CancellationToken>()).Returns(Result<UsuarioDetalle>.Success(new UsuarioDetalle(
            id, "ana", "Ana", "Pérez", null, true, esSistema, true, false, null, null, [], [], [])));

    private Task<Result<ClaveCambiada>> CambiarAsync(string actual = Actual, string nueva = Nueva) =>
        _cambio.ExecuteAsync(new CambioClaveCommand(UsuarioId, SesionId, "ana", actual, nueva, Ip), _ct);

    private Task EventoAsync(string tipo, int? actor) =>
        _eventos.Received(1).RegistrarAsync(Arg.Is<EventoSeguridad>(e =>
            e.UsuarioId == UsuarioId && e.Tipo == tipo && e.ActorUserId == actor && e.Ip == Ip), Arg.Any<CancellationToken>());

    private async Task NoGuardoNadaAsync()
    {
        await _usuarios.DidNotReceiveWithAnyArgs().GuardarClaveAsync(default!, _ct);
        await _usuarios.DidNotReceiveWithAnyArgs().InvalidarSesionesAsync(default, default, _ct);
    }

    [Fact]
    public async Task Cambiar_la_clave_guarda_el_hash_cierra_las_otras_sesiones_y_devuelve_un_token_nuevo()
    {
        var resultado = await CambiarAsync();

        resultado.IsSuccess.ShouldBeTrue();
        resultado.Value!.AccessToken.ShouldBe("jwt-nuevo");
        await _bloqueo.Received(1).BloquearAsync(Arg.Any<CancellationToken>());
        await _usuarios.Received(1).GuardarClaveAsync(
            new GuardadoClaveCommand(UsuarioId, $"hash({Nueva})", false, UsuarioId, Stamp), Arg.Any<CancellationToken>());
        // El stamp nuevo corta los tokens de las otras sesiones; esta queda abierta.
        await _usuarios.Received(1).InvalidarSesionesAsync(UsuarioId, SesionId, Arg.Any<CancellationToken>());
        await EventoAsync(TiposEventoSeguridad.CambioClave, null);
    }

    [Fact]
    public async Task La_clave_nueva_tiene_que_cumplir_la_politica()
    {
        var resultado = await CambiarAsync(nueva: "corta");

        resultado.FirstError.Code.ShouldBe("SEG_CLAVE_LONGITUD");
        (await CambiarAsync(nueva: "la clave de ANA es esta")).FirstError.ShouldBe(Errors.Seguridad.ClaveContieneUsuario);
        await NoGuardoNadaAsync();
    }

    [Fact]
    public async Task La_clave_nueva_no_puede_ser_igual_a_la_actual()
    {
        (await CambiarAsync(nueva: Actual)).FirstError.ShouldBe(Errors.Seguridad.ClaveIgualActual);

        await NoGuardoNadaAsync();
    }

    [Fact]
    public async Task Si_el_usuario_cambio_mientras_se_verificaba_no_cierra_sesiones_ni_da_token()
    {
        // Un reseteo o un cambio desde otra sesión se metió en el medio: el stamp ya no es el leído.
        _usuarios.GuardarClaveAsync(Arg.Any<GuardadoClaveCommand>(), Arg.Any<CancellationToken>()).Returns(false);

        (await CambiarAsync()).FirstError.ShouldBe(Errors.Seguridad.SesionInvalida);

        await _usuarios.DidNotReceiveWithAnyArgs().InvalidarSesionesAsync(default, default, _ct);
        await _eventos.DidNotReceiveWithAnyArgs().RegistrarAsync(default!, _ct);
        _emisor.DidNotReceiveWithAnyArgs().Emitir(default!);
    }

    [Fact]
    public async Task Una_clave_actual_incorrecta_responde_422_y_cuenta_como_intento_fallido()
    {
        var resultado = await CambiarAsync(actual: "no es la clave");

        resultado.FirstError.ShouldBe(Errors.Seguridad.ClaveActualIncorrecta);
        await _sesiones.Received(1).RegistrarIngresoFallidoAsync(UsuarioId, 5, Ahora.AddMinutes(15), Arg.Any<CancellationToken>());
        await EventoAsync(TiposEventoSeguridad.LoginFallido, null);
        await NoGuardoNadaAsync();
    }

    [Fact]
    public async Task El_intento_que_llega_al_maximo_bloquea()
    {
        _sesiones.RegistrarIngresoFallidoAsync(UsuarioId, 5, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await CambiarAsync(actual: "no es la clave");

        resultado.FirstError.Code.ShouldBe("SEG_USUARIO_BLOQUEADO");
        await EventoAsync(TiposEventoSeguridad.Bloqueo, null);
    }

    [Fact]
    public async Task Bloqueado_no_verifica_la_clave_actual()
    {
        _sesiones.GetDatosIngresoAsync("ana", Arg.Any<CancellationToken>())
            .Returns(new DatosIngreso(UsuarioId, Hash, true, Ahora.AddMinutes(3), Stamp));

        (await CambiarAsync()).FirstError.Code.ShouldBe("SEG_USUARIO_BLOQUEADO");

        _hasher.DidNotReceiveWithAnyArgs().Verificar(default!, default!);
        await NoGuardoNadaAsync();
    }

    [Fact]
    public async Task El_reseteo_genera_una_clave_temporal_y_le_cierra_todas_las_sesiones()
    {
        var resultado = await _reseteo.ExecuteAsync(UsuarioId, AdminId, Ip, null, _ct);

        resultado.IsSuccess.ShouldBeTrue();
        var temporal = resultado.Value!;
        temporal.UsuarioId.ShouldBe(UsuarioId);
        temporal.Clave.Length.ShouldBe(14);
        await _bloqueo.Received(1).BloquearAsync(Arg.Any<CancellationToken>());
        // Temporal: la tiene que cambiar al entrar. Guardar la clave también lo desbloquea.
        await _usuarios.Received(1).GuardarClaveAsync(
            new GuardadoClaveCommand(UsuarioId, $"hash({temporal.Clave})", true, AdminId), Arg.Any<CancellationToken>());
        await _usuarios.Received(1).InvalidarSesionesAsync(UsuarioId, null, Arg.Any<CancellationToken>());
        await EventoAsync(TiposEventoSeguridad.ReseteoClave, AdminId);
    }

    [Fact]
    public async Task Cada_reseteo_da_una_clave_distinta()
    {
        var primera = (await _reseteo.ExecuteAsync(UsuarioId, AdminId, Ip, null, _ct)).Value!.Clave;
        var segunda = (await _reseteo.ExecuteAsync(UsuarioId, AdminId, Ip, null, _ct)).Value!.Clave;

        primera.ShouldNotBe(segunda);
    }

    [Fact]
    public async Task No_se_resetea_ni_se_le_cierran_las_sesiones_a_SISTEMA_ni_a_un_usuario_inexistente()
    {
        Existe(1, esSistema: true);
        _usuarios.GetDetalleAsync(99, Arg.Any<CancellationToken>())
            .Returns(Result<UsuarioDetalle>.Failure(Errors.Seguridad.UsuarioNoEncontrado));

        (await _reseteo.ExecuteAsync(1, AdminId, Ip, null, _ct)).FirstError.ShouldBe(Errors.Seguridad.UsuarioSistema);
        (await _reseteo.ExecuteAsync(99, AdminId, Ip, null, _ct)).FirstError.ShouldBe(Errors.Seguridad.UsuarioNoEncontrado);
        (await _cierre.ExecuteAsync(1, AdminId, Ip, _ct)).FirstError.ShouldBe(Errors.Seguridad.UsuarioSistema);
        (await _cierre.ExecuteAsync(99, AdminId, Ip, _ct)).FirstError.ShouldBe(Errors.Seguridad.UsuarioNoEncontrado);
        await NoGuardoNadaAsync();
    }

    [Fact]
    public async Task Si_el_usuario_se_dio_de_baja_en_el_medio_el_reseteo_no_devuelve_clave()
    {
        _usuarios.GuardarClaveAsync(Arg.Any<GuardadoClaveCommand>(), Arg.Any<CancellationToken>()).Returns(false);

        (await _reseteo.ExecuteAsync(UsuarioId, AdminId, Ip, null, _ct)).FirstError.ShouldBe(Errors.Seguridad.UsuarioNoEncontrado);

        await _eventos.DidNotReceiveWithAnyArgs().RegistrarAsync(default!, _ct);
    }

    [Fact]
    public async Task Cerrar_las_sesiones_de_un_usuario_las_revoca_todas_y_queda_en_la_bitacora()
    {
        (await _cierre.ExecuteAsync(UsuarioId, AdminId, Ip, _ct)).IsSuccess.ShouldBeTrue();

        await _bloqueo.Received(1).BloquearAsync(Arg.Any<CancellationToken>());
        await _usuarios.Received(1).InvalidarSesionesAsync(UsuarioId, null, Arg.Any<CancellationToken>());
        await EventoAsync(TiposEventoSeguridad.CierreSesiones, AdminId);
    }
}
