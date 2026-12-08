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
/// Ramas del alta, la modificación y la baja de usuarios: SISTEMA, autobaja, sesiones invalidadas, bitácora y la
/// regla del último administrador (mirada antes y después de escribir, con el bloqueo tomado).
/// </summary>
public class UsuarioUseCaseTests
{
    private const int Actor = 7;
    private const int UsuarioId = 10;
    private static readonly byte[] Version = [1, 2, 3];

    // Variables tipadas: con colecciones literales, Returns(x, []) tomaría el [] como el params vacío.
    private static readonly IReadOnlyList<AccesoPermiso> ConAdministrador = [new AccesoPermiso(1, true, null)];
    private static readonly IReadOnlyList<AccesoPermiso> SinAdministrador = [];

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IUsuarioRepository _usuarios = Substitute.For<IUsuarioRepository>();
    private readonly IGrupoRepository _grupos = Substitute.For<IGrupoRepository>();
    private readonly IPermisoRepository _permisos = Substitute.For<IPermisoRepository>();
    private readonly IEventoSeguridadRepository _eventos = Substitute.For<IEventoSeguridadRepository>();
    private readonly IBloqueoSeguridad _bloqueo = Substitute.For<IBloqueoSeguridad>();
    private readonly AddUsuarioUseCase _alta;
    private readonly UpdateUsuarioUseCase _modificacion;
    private readonly DeleteUsuarioUseCase _baja;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public UsuarioUseCaseTests()
    {
        var validador = new ValidadorAccesos(_grupos, _permisos);
        var guardia = new GuardiaAdministradores(_usuarios);
        _alta = new AddUsuarioUseCase(_unitOfWork, _usuarios, _eventos, _bloqueo, validador);
        _modificacion = new UpdateUsuarioUseCase(_unitOfWork, _usuarios, _eventos, _bloqueo, validador, guardia);
        _baja = new DeleteUsuarioUseCase(_unitOfWork, _usuarios, _eventos, _bloqueo, guardia);

        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>())
            .Returns(l => l.Arg<Func<CancellationToken, Task<Result>>>()(l.Arg<CancellationToken>()));
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result<int>>>>(), Arg.Any<CancellationToken>())
            .Returns(l => l.Arg<Func<CancellationToken, Task<Result<int>>>>()(l.Arg<CancellationToken>()));
        _grupos.BuscarInexistentesAsync(Arg.Any<IReadOnlyList<int>>(), Arg.Any<CancellationToken>()).Returns([]);
        _permisos.BuscarInexistentesAsync(Arg.Any<IReadOnlyList<int>>(), Arg.Any<CancellationToken>()).Returns([]);
        _usuarios.AddAsync(Arg.Any<AltaUsuarioCommand>(), Arg.Any<CancellationToken>()).Returns(Result<int>.Success(UsuarioId));
        _usuarios.UpdateAsync(Arg.Any<ModificacionUsuarioCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
        _usuarios.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
        _usuarios.GetDetalleAsync(UsuarioId, Arg.Any<CancellationToken>())
            .Returns(Result<UsuarioDetalle>.Success(ReglasPermisosTests.Usuario([], [])));
        SinAdministradores();
    }

    [Fact]
    public async Task Alta_valida_todo_junto_y_no_escribe_si_hay_errores()
    {
        _grupos.BuscarInexistentesAsync(Arg.Any<IReadOnlyList<int>>(), Arg.Any<CancellationToken>()).Returns([99]);

        var resultado = await _alta.ExecuteAsync(Alta([99, 99]), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(["SEG_GRUPO_REPETIDO", "SEG_REFERENCIA_INEXISTENTE"]);
        await _usuarios.DidNotReceive().AddAsync(Arg.Any<AltaUsuarioCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Alta_toma_el_bloqueo_y_registra_el_evento()
    {
        (await _alta.ExecuteAsync(Alta([]), _ct)).IsSuccess.ShouldBeTrue();

        Received.InOrder(() =>
        {
            _bloqueo.BloquearAsync(Arg.Any<CancellationToken>());
            _usuarios.AddAsync(Arg.Any<AltaUsuarioCommand>(), Arg.Any<CancellationToken>());
            _eventos.RegistrarAsync(new EventoSeguridad(UsuarioId, TiposEventoSeguridad.Alta, Actor), Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Modificar_a_SISTEMA_devuelve_422_sin_escribir()
    {
        Existe(ReglasPermisosTests.Usuario([], [], esSistema: true));

        (await _modificacion.ExecuteAsync(Modificacion(), _ct)).Errors.Single().Code.ShouldBe("SEG_USUARIO_SISTEMA");
        await _usuarios.DidNotReceive().UpdateAsync(Arg.Any<ModificacionUsuarioCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Desactivarse_a_si_mismo_devuelve_422_pero_modificar_sus_datos_si_se_puede()
    {
        (await _modificacion.ExecuteAsync(Modificacion(actor: UsuarioId, activo: false), _ct)).Errors.Single().Code
            .ShouldBe("SEG_AUTOBAJA");
        (await _modificacion.ExecuteAsync(Modificacion(actor: UsuarioId), _ct)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Desactivar_invalida_las_sesiones_y_registra_la_desactivacion()
    {
        (await _modificacion.ExecuteAsync(Modificacion(activo: false), _ct)).IsSuccess.ShouldBeTrue();

        await _usuarios.Received(1).InvalidarSesionesAsync(UsuarioId, null, Arg.Any<CancellationToken>());
        await _eventos.Received(1).RegistrarAsync(
            new EventoSeguridad(UsuarioId, TiposEventoSeguridad.Desactivacion, Actor), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Reactivar_registra_la_activacion_sin_invalidar_sesiones()
    {
        Existe(ReglasPermisosTests.Usuario([], [], activo: false));

        (await _modificacion.ExecuteAsync(Modificacion(), _ct)).IsSuccess.ShouldBeTrue();

        await _usuarios.DidNotReceive().InvalidarSesionesAsync(Arg.Any<int>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>());
        await _eventos.Received(1).RegistrarAsync(
            new EventoSeguridad(UsuarioId, TiposEventoSeguridad.Activacion, Actor), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Solo_registra_cambio_de_accesos_cuando_cambian()
    {
        (await _modificacion.ExecuteAsync(Modificacion(), _ct)).IsSuccess.ShouldBeTrue();
        await _eventos.DidNotReceive().RegistrarAsync(Arg.Any<EventoSeguridad>(), Arg.Any<CancellationToken>());

        (await _modificacion.ExecuteAsync(Modificacion(grupoIds: [4]), _ct)).IsSuccess.ShouldBeTrue();
        await _eventos.Received(1).RegistrarAsync(
            Arg.Is<EventoSeguridad>(e => e.Tipo == TiposEventoSeguridad.AccesosModificados && e.Detalle != null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Renombrar_registra_el_nombre_viejo_y_el_nuevo()
    {
        (await _modificacion.ExecuteAsync(Modificacion(nombreUsuario: "ana.perez"), _ct)).IsSuccess.ShouldBeTrue();

        await _eventos.Received(1).RegistrarAsync(
            new EventoSeguridad(UsuarioId, TiposEventoSeguridad.NombreUsuarioModificado, Actor, "usuario -> ana.perez"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_habia_administrador_y_el_cambio_no_deja_ninguno_devuelve_422()
    {
        // Antes de escribir hay uno; después, ninguno.
        _usuarios.GetAccesosAsync(CodigosPermiso.UsuariosAdministrar, Arg.Any<CancellationToken>()).Returns(ConAdministrador, SinAdministrador);

        (await _modificacion.ExecuteAsync(Modificacion(activo: false), _ct)).Errors.Single().Code.ShouldBe("SEG_ULTIMO_ADMINISTRADOR");
    }

    [Fact]
    public async Task Sin_administradores_desde_antes_no_bloquea_los_cambios()
    {
        (await _modificacion.ExecuteAsync(Modificacion(activo: false), _ct)).IsSuccess.ShouldBeTrue();
        (await _baja.ExecuteAsync(new BajaUsuarioCommand(Actor, UsuarioId, Version), _ct)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Se_cuentan_los_administradores_recien_con_el_bloqueo_tomado()
    {
        // Con un administrador previo, la guardia mira antes y después de escribir.
        _usuarios.GetAccesosAsync(CodigosPermiso.UsuariosAdministrar, Arg.Any<CancellationToken>()).Returns(ConAdministrador);

        await _modificacion.ExecuteAsync(Modificacion(activo: false), _ct);

        Received.InOrder(() =>
        {
            _bloqueo.BloquearAsync(Arg.Any<CancellationToken>());
            _usuarios.GetAccesosAsync(CodigosPermiso.UsuariosAdministrar, Arg.Any<CancellationToken>());
            _usuarios.UpdateAsync(Arg.Any<ModificacionUsuarioCommand>(), Arg.Any<CancellationToken>());
            _usuarios.GetAccesosAsync(CodigosPermiso.UsuariosAdministrar, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Baja_de_si_mismo_o_de_SISTEMA_devuelve_422_sin_escribir()
    {
        (await _baja.ExecuteAsync(new BajaUsuarioCommand(UsuarioId, UsuarioId, Version), _ct)).Errors.Single().Code.ShouldBe("SEG_AUTOBAJA");

        Existe(ReglasPermisosTests.Usuario([], [], esSistema: true));
        (await _baja.ExecuteAsync(new BajaUsuarioCommand(Actor, UsuarioId, Version), _ct)).Errors.Single().Code
            .ShouldBe("SEG_USUARIO_SISTEMA");

        await _usuarios.DidNotReceive().SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Baja_invalida_las_sesiones_y_registra_la_baja()
    {
        (await _baja.ExecuteAsync(new BajaUsuarioCommand(Actor, UsuarioId, Version), _ct)).IsSuccess.ShouldBeTrue();

        await _usuarios.Received(1).InvalidarSesionesAsync(UsuarioId, null, Arg.Any<CancellationToken>());
        await _eventos.Received(1).RegistrarAsync(new EventoSeguridad(UsuarioId, TiposEventoSeguridad.Baja, Actor), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sin_usuario_o_sin_version_no_hace_nada()
    {
        (await _modificacion.ExecuteAsync(Modificacion(actor: 0), _ct)).Errors.Single().Code.ShouldBe("GEN_USUARIO_REQUERIDO");
        (await _baja.ExecuteAsync(new BajaUsuarioCommand(Actor, UsuarioId, []), _ct)).Errors.Single().Code.ShouldBe("GEN_VERSION_REQUERIDA");
        await _usuarios.DidNotReceive().GetDetalleAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    private void Existe(UsuarioDetalle detalle) =>
        _usuarios.GetDetalleAsync(UsuarioId, Arg.Any<CancellationToken>()).Returns(Result<UsuarioDetalle>.Success(detalle));

    private void SinAdministradores() =>
        _usuarios.GetAccesosAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(SinAdministrador);

    private static AltaUsuarioCommand Alta(IReadOnlyList<int> grupoIds) =>
        new(Actor, "aperez", "Ana", "Pérez", null, grupoIds, []);

    // "usuario" es el login de ReglasPermisosTests.Usuario: por defecto no se renombra.
    private static ModificacionUsuarioCommand Modificacion(
        int actor = Actor, bool activo = true, IReadOnlyList<int>? grupoIds = null, string nombreUsuario = "usuario") =>
        new(actor, UsuarioId, Version, nombreUsuario, "Ana", "Pérez", null, activo, grupoIds ?? [], []);
}
