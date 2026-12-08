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
/// Ramas del login: usuario inexistente, bloqueado, clave incorrecta (con el bloqueo al llegar al máximo), inactivo,
/// ingreso correcto con y sin rehash, y la validación de la sesión en cada request.
/// </summary>
public class IngresoUseCaseTests
{
    private const int UsuarioId = 10;
    private const string Hash = "hash-guardado";
    private const string Clave = "clave correcta";
    private const string Ip = "10.0.0.5";
    private static readonly DateTime Ahora = new(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Stamp = Guid.NewGuid();
    private static readonly ParametrosIngreso Parametros = new(5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(12));

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ISesionRepository _sesiones = Substitute.For<ISesionRepository>();
    private readonly IEventoSeguridadRepository _eventos = Substitute.For<IEventoSeguridadRepository>();
    private readonly IHasherClaves _hasher = Substitute.For<IHasherClaves>();
    private readonly IEmisorTokens _emisor = Substitute.For<IEmisorTokens>();
    private readonly AddSesionUseCase _ingreso;
    private readonly ValidarSesionUseCase _validacion;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public IngresoUseCaseTests()
    {
        _ingreso = new AddSesionUseCase(_unitOfWork, _sesiones, _eventos, _hasher, _emisor, Parametros,
            new RelojFijo(new DateTimeOffset(Ahora)));
        _validacion = new ValidarSesionUseCase(_sesiones);

        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>())
            .Returns(l => l.Arg<Func<CancellationToken, Task<Result>>>()(l.Arg<CancellationToken>()));
        _hasher.Verificar(Arg.Any<string>(), Arg.Any<string>()).Returns(ResultadoVerificacionClave.Incorrecta);
        _hasher.Verificar(Hash, Clave).Returns(ResultadoVerificacionClave.Correcta);
        _hasher.Hashear(Arg.Any<string>()).Returns("hash-nuevo");
        _sesiones.GetVigenteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(l => Vigente(l.Arg<Guid>()));
        _emisor.Emitir(Arg.Any<SesionVigente>()).Returns(new TokenAcceso("jwt", Ahora.AddMinutes(15)));
        _sesiones.RegistrarIngresoAsync(Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
    }

    private static SesionVigente Vigente(Guid sesionId, Guid? stamp = null) => new(
        sesionId, UsuarioId, "ana", "Ana", "Pérez", stamp ?? Guid.Empty, false, Ahora.AddHours(12), ["VENTAS_VER"]);

    private void Existe(bool activo = true, DateTime? bloqueadoHasta = null, string? hash = Hash) =>
        _sesiones.GetDatosIngresoAsync("ana", Arg.Any<CancellationToken>())
            .Returns(new DatosIngreso(UsuarioId, hash, activo, bloqueadoHasta, Stamp));

    private Task<Result<SesionIniciada>> IngresarAsync(string clave = Clave, string nombre = " ana ") =>
        _ingreso.ExecuteAsync(new IngresoCommand(nombre, clave, Ip, "MIGASOFT.App 1.0"), _ct);

    private Task EventoAsync(int? usuarioId, string tipo, string? detalle = null) =>
        _eventos.Received(1).RegistrarAsync(
            Arg.Is<EventoSeguridad>(e => e.UsuarioId == usuarioId && e.Tipo == tipo && e.Ip == Ip && e.ActorUserId == null
                && (detalle == null || e.Detalle == detalle)),
            Arg.Any<CancellationToken>());

    [Fact]
    public async Task Usuario_inexistente_igual_hashea_y_registra_el_fallo_sin_el_nombre()
    {
        var resultado = await IngresarAsync();

        resultado.FirstError.ShouldBe(Errors.Seguridad.CredencialesInvalidas);
        // Hashear cuesta lo mismo que verificar: un nombre inexistente tarda igual que uno real.
        _hasher.Received(1).Hashear(Clave);
        await EventoAsync(null, TiposEventoSeguridad.LoginFallido);
        await _eventos.Received(1).RegistrarAsync(Arg.Is<EventoSeguridad>(e => e.Detalle == null), Arg.Any<CancellationToken>());
        await _sesiones.DidNotReceiveWithAnyArgs().RegistrarIngresoFallidoAsync(default, default, default, _ct);
    }

    [Fact]
    public async Task Bloqueado_no_verifica_la_clave_y_dice_cuantos_minutos_faltan()
    {
        Existe(bloqueadoHasta: Ahora.AddMinutes(7).AddSeconds(10));

        var resultado = await IngresarAsync();

        resultado.FirstError.Code.ShouldBe("SEG_USUARIO_BLOQUEADO");
        resultado.FirstError.Message.ShouldContain("8 minutos");
        _hasher.DidNotReceiveWithAnyArgs().Verificar(default!, default!);
        await EventoAsync(UsuarioId, TiposEventoSeguridad.LoginRechazado);
        await _sesiones.DidNotReceiveWithAnyArgs().AbrirAsync(default!, _ct);
    }

    [Fact]
    public async Task Un_bloqueo_vencido_deja_ingresar()
    {
        Existe(bloqueadoHasta: Ahora.AddSeconds(-1));

        (await IngresarAsync()).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Clave_incorrecta_suma_un_intento_y_responde_lo_mismo_que_un_usuario_inexistente()
    {
        Existe();

        var resultado = await IngresarAsync("otra clave");

        resultado.FirstError.ShouldBe(Errors.Seguridad.CredencialesInvalidas);
        await _sesiones.Received(1).RegistrarIngresoFallidoAsync(UsuarioId, 5, Ahora.AddMinutes(15), Arg.Any<CancellationToken>());
        await EventoAsync(UsuarioId, TiposEventoSeguridad.LoginFallido);
        await _eventos.DidNotReceive().RegistrarAsync(
            Arg.Is<EventoSeguridad>(e => e.Tipo == TiposEventoSeguridad.Bloqueo), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task El_intento_que_llega_al_maximo_bloquea_y_lo_avisa()
    {
        Existe();
        _sesiones.RegistrarIngresoFallidoAsync(UsuarioId, 5, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await IngresarAsync("otra clave");

        resultado.FirstError.Code.ShouldBe("SEG_USUARIO_BLOQUEADO");
        resultado.FirstError.Message.ShouldContain("15 minutos");
        await EventoAsync(UsuarioId, TiposEventoSeguridad.LoginFallido);
        await EventoAsync(UsuarioId, TiposEventoSeguridad.Bloqueo);
    }

    [Fact]
    public async Task Sin_clave_asignada_cuenta_como_clave_incorrecta()
    {
        Existe(hash: null);

        var resultado = await IngresarAsync();

        resultado.FirstError.ShouldBe(Errors.Seguridad.CredencialesInvalidas);
        _hasher.Received(1).Hashear(Clave);
        await EventoAsync(UsuarioId, TiposEventoSeguridad.LoginFallido);
    }

    [Fact]
    public async Task Inactivo_con_la_clave_correcta_se_rechaza_igual_que_una_clave_incorrecta()
    {
        Existe(activo: false);

        var resultado = await IngresarAsync();

        resultado.FirstError.ShouldBe(Errors.Seguridad.CredencialesInvalidas);
        await EventoAsync(UsuarioId, TiposEventoSeguridad.LoginRechazado, "Usuario inactivo.");
        await _sesiones.DidNotReceiveWithAnyArgs().AbrirAsync(default!, _ct);
    }

    [Fact]
    public async Task Ingreso_correcto_abre_la_sesion_con_el_tope_y_guarda_solo_el_hash_del_refresh()
    {
        Existe();

        var resultado = await IngresarAsync();

        resultado.IsSuccess.ShouldBeTrue();
        var sesion = resultado.Value!;
        sesion.AccessToken.ShouldBe("jwt");
        sesion.Sesion.Permisos.ShouldBe(["VENTAS_VER"]);
        await _sesiones.Received(1).RegistrarIngresoAsync(UsuarioId, null, Stamp, Arg.Any<CancellationToken>());
        await _sesiones.Received(1).AbrirAsync(Arg.Is<AperturaSesionCommand>(a =>
            a.UsuarioId == UsuarioId && a.SesionId == sesion.Sesion.SesionId && a.ExpiraUtc == Ahora.AddHours(12)
            && a.RefreshTokenHash.SequenceEqual(TokenRefresco.Hashear(sesion.RefreshToken)) && a.Ip == Ip
            && a.Cliente == "MIGASOFT.App 1.0"), Arg.Any<CancellationToken>());
        await EventoAsync(UsuarioId, TiposEventoSeguridad.LoginOk);
        _hasher.DidNotReceiveWithAnyArgs().Hashear(default!);
    }

    [Fact]
    public async Task Ingreso_correcto_con_un_hash_viejo_lo_guarda_de_nuevo()
    {
        Existe();
        _hasher.Verificar(Hash, Clave).Returns(ResultadoVerificacionClave.CorrectaRehashear);

        (await IngresarAsync()).IsSuccess.ShouldBeTrue();

        await _sesiones.Received(1).RegistrarIngresoAsync(UsuarioId, "hash-nuevo", Stamp, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_el_usuario_cambio_mientras_se_verificaba_la_clave_no_abre_sesion()
    {
        // Le cambiaron la clave, le cerraron las sesiones o lo bloquearon en el medio: el repositorio no aplica el ingreso.
        Existe();
        _sesiones.RegistrarIngresoAsync(UsuarioId, null, Stamp, Arg.Any<CancellationToken>()).Returns(false);

        (await IngresarAsync()).FirstError.ShouldBe(Errors.Seguridad.CredencialesInvalidas);

        await _sesiones.DidNotReceiveWithAnyArgs().AbrirAsync(default!, _ct);
        _emisor.DidNotReceiveWithAnyArgs().Emitir(default!);
        // La transacción se deshizo: el rechazo queda en la bitácora igual, como los demás.
        await EventoAsync(UsuarioId, TiposEventoSeguridad.LoginRechazado, "El usuario cambió mientras se verificaba la clave.");
        await _eventos.DidNotReceive().RegistrarAsync(
            Arg.Is<EventoSeguridad>(e => e.Tipo == TiposEventoSeguridad.LoginOk), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Cada_refresh_token_es_distinto_y_su_hash_es_SHA256()
    {
        var tokens = Enumerable.Range(0, 100).Select(_ => TokenRefresco.Generar()).ToList();

        tokens.Distinct().Count().ShouldBe(100);
        tokens.ShouldAllBe(t => t.Length >= 43);
        TokenRefresco.Hashear(tokens[0]).Length.ShouldBe(32);
        TokenRefresco.Hashear(tokens[0]).ShouldBe(TokenRefresco.Hashear(tokens[0]));
    }

    [Fact]
    public async Task La_sesion_vale_solo_para_su_usuario_y_su_SecurityStamp()
    {
        var sesionId = Guid.NewGuid();
        var stamp = Guid.NewGuid();
        _sesiones.GetVigenteAsync(sesionId, Arg.Any<CancellationToken>()).Returns(Vigente(sesionId, stamp));

        (await _validacion.ExecuteAsync(sesionId, UsuarioId, stamp, _ct)).ShouldNotBeNull();
        (await _validacion.ExecuteAsync(sesionId, UsuarioId + 1, stamp, _ct)).ShouldBeNull();
        (await _validacion.ExecuteAsync(sesionId, UsuarioId, Guid.NewGuid(), _ct)).ShouldBeNull();
    }

    [Fact]
    public async Task Una_sesion_cerrada_o_vencida_no_vale()
    {
        var sesionId = Guid.NewGuid();
        _sesiones.GetVigenteAsync(sesionId, Arg.Any<CancellationToken>()).Returns((SesionVigente?)null);

        (await _validacion.ExecuteAsync(sesionId, UsuarioId, Guid.Empty, _ct)).ShouldBeNull();
    }
}
