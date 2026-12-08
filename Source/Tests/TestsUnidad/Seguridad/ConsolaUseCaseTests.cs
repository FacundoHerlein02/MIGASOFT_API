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
/// Los casos de uso de los comandos de consola: el primer administrador (crear-admin) y el reseteo de recuperación
/// (resetear-clave). El autor es SISTEMA y quién corrió el comando queda en el Detalle de la bitácora.
/// </summary>
public class ConsolaUseCaseTests
{
    private const int NuevoId = 7;
    private const int GrupoAdministradores = 1;
    private const string Origen = "Consola del servidor: OFICINA\\facu en SERVIDOR1.";

    // Variables tipadas: con colecciones literales, Returns(x, []) tomaría el [] como el params vacío.
    private static readonly IReadOnlyList<AccesoPermiso> ConAdministrador = [new AccesoPermiso(NuevoId, true, null)];
    private static readonly IReadOnlyList<AccesoPermiso> SinAdministrador = [];

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IUsuarioRepository _usuarios = Substitute.For<IUsuarioRepository>();
    private readonly IGrupoRepository _grupos = Substitute.For<IGrupoRepository>();
    private readonly ISesionRepository _sesiones = Substitute.For<ISesionRepository>();
    private readonly IEventoSeguridadRepository _eventos = Substitute.For<IEventoSeguridadRepository>();
    private readonly IHasherClaves _hasher = Substitute.For<IHasherClaves>();
    private readonly IBloqueoSeguridad _bloqueo = Substitute.For<IBloqueoSeguridad>();
    private readonly AddAdministradorInicialUseCase _crearAdmin;
    private readonly AddReseteoClaveConsolaUseCase _resetear;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static readonly AltaAdministradorInicialCommand Alta = new("ana.admin", "Ana", "Admin", Origen);

    public ConsolaUseCaseTests()
    {
        _crearAdmin = new AddAdministradorInicialUseCase(_unitOfWork, _usuarios, _grupos, _eventos, _hasher, _bloqueo,
            new GuardiaAdministradores(_usuarios));
        _resetear = new AddReseteoClaveConsolaUseCase(_sesiones,
            new AddReseteoClaveUseCase(_unitOfWork, _usuarios, _eventos, _hasher, _bloqueo));

        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>())
            .Returns(l => l.Arg<Func<CancellationToken, Task<Result>>>()(l.Arg<CancellationToken>()));
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result<int>>>>(), Arg.Any<CancellationToken>())
            .Returns(l => l.Arg<Func<CancellationToken, Task<Result<int>>>>()(l.Arg<CancellationToken>()));
        _hasher.Hashear(Arg.Any<string>()).Returns(l => $"hash({l.Arg<string>()})");
        _grupos.GetIdPorCodigoAsync(CodigosGrupo.Administradores, Arg.Any<CancellationToken>()).Returns(GrupoAdministradores);
        _usuarios.AddAsync(Arg.Any<AltaUsuarioCommand>(), Arg.Any<CancellationToken>()).Returns(Result<int>.Success(NuevoId));
        _usuarios.GuardarClaveAsync(Arg.Any<GuardadoClaveCommand>(), Arg.Any<CancellationToken>()).Returns(true);
        // Antes del alta no hay administrador; después, el nuevo.
        Accesos(SinAdministrador, ConAdministrador);
    }

    private void Accesos(IReadOnlyList<AccesoPermiso> primero, params IReadOnlyList<AccesoPermiso>[] siguientes) =>
        _usuarios.GetAccesosAsync(CodigosPermiso.UsuariosAdministrar, Arg.Any<CancellationToken>()).Returns(primero, siguientes);

    private async Task NoCreoNadaAsync()
    {
        await _usuarios.DidNotReceiveWithAnyArgs().GuardarClaveAsync(default!, _ct);
        await _eventos.DidNotReceiveWithAnyArgs().RegistrarAsync(default!, _ct);
    }

    [Fact]
    public async Task Crear_admin_lo_da_de_alta_en_ADMINISTRADORES_con_clave_temporal_y_SISTEMA_como_autor()
    {
        var resultado = await _crearAdmin.ExecuteAsync(Alta, _ct);

        resultado.IsSuccess.ShouldBeTrue();
        var temporal = resultado.Value!;
        temporal.UsuarioId.ShouldBe(NuevoId);
        temporal.Clave.Length.ShouldBe(14);
        await _bloqueo.Received(1).BloquearAsync(Arg.Any<CancellationToken>());
        await _usuarios.Received(1).AddAsync(Arg.Is<AltaUsuarioCommand>(a =>
            a.UserId == UsuarioSistema.Id && a.NombreUsuario == "ana.admin" && a.Nombre == "Ana" && a.Apellido == "Admin"
            && a.Email == null && a.GrupoIds.SequenceEqual(new[] { GrupoAdministradores }) && a.Excepciones.Count == 0),
            Arg.Any<CancellationToken>());
        await _usuarios.Received(1).GuardarClaveAsync(
            new GuardadoClaveCommand(NuevoId, $"hash({temporal.Clave})", true, UsuarioSistema.Id), Arg.Any<CancellationToken>());
        await _eventos.Received(1).RegistrarAsync(
            new EventoSeguridad(NuevoId, TiposEventoSeguridad.Alta, UsuarioSistema.Id, Origen), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Si_ya_hay_un_administrador_activo_crear_admin_no_crea_nada()
    {
        Accesos(ConAdministrador);

        (await _crearAdmin.ExecuteAsync(Alta, _ct)).FirstError.ShouldBe(Errors.Seguridad.AdministradorExistente);

        await _usuarios.DidNotReceiveWithAnyArgs().AddAsync(default!, _ct);
        await NoCreoNadaAsync();
    }

    [Fact]
    public async Task Sin_el_grupo_ADMINISTRADORES_crear_admin_no_abre_la_transaccion()
    {
        _grupos.GetIdPorCodigoAsync(CodigosGrupo.Administradores, Arg.Any<CancellationToken>()).Returns((int?)null);

        (await _crearAdmin.ExecuteAsync(Alta, _ct)).FirstError.ShouldBe(Errors.Seguridad.GrupoAdministradoresNoDisponible);

        await _bloqueo.DidNotReceiveWithAnyArgs().BloquearAsync(_ct);
        await _usuarios.DidNotReceiveWithAnyArgs().AddAsync(default!, _ct);
    }

    [Fact]
    public async Task Si_el_alta_no_deja_un_administrador_crear_admin_falla_para_que_se_deshaga()
    {
        // ADMINISTRADORES inactivo o sin USUARIOS_ADMINISTRAR: el usuario se insertó, pero no quedó administrador.
        Accesos(SinAdministrador, SinAdministrador);

        (await _crearAdmin.ExecuteAsync(Alta, _ct)).FirstError.ShouldBe(Errors.Seguridad.GrupoAdministradoresNoDisponible);

        await _eventos.DidNotReceiveWithAnyArgs().RegistrarAsync(default!, _ct);
    }

    [Fact]
    public async Task Un_nombre_de_usuario_en_uso_corta_crear_admin()
    {
        _usuarios.AddAsync(Arg.Any<AltaUsuarioCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result<int>.Failure(Errors.Seguridad.NombreUsuarioEnUso));

        (await _crearAdmin.ExecuteAsync(Alta, _ct)).FirstError.ShouldBe(Errors.Seguridad.NombreUsuarioEnUso);

        await NoCreoNadaAsync();
    }

    [Fact]
    public async Task Resetear_clave_busca_al_usuario_por_nombre_y_resetea_con_SISTEMA_como_autor()
    {
        _sesiones.GetDatosIngresoAsync("ana.admin", Arg.Any<CancellationToken>()).Returns(new DatosIngreso(NuevoId, null, true, null, Guid.NewGuid()));
        _usuarios.GetDetalleAsync(NuevoId, Arg.Any<CancellationToken>()).Returns(Result<UsuarioDetalle>.Success(new UsuarioDetalle(
            NuevoId, "ana.admin", "Ana", "Admin", null, true, false, true, false, null, null, [], [], [])));

        var resultado = await _resetear.ExecuteAsync("ana.admin", Origen, _ct);

        resultado.IsSuccess.ShouldBeTrue();
        await _usuarios.Received(1).GuardarClaveAsync(
            new GuardadoClaveCommand(NuevoId, $"hash({resultado.Value!.Clave})", true, UsuarioSistema.Id), Arg.Any<CancellationToken>());
        await _usuarios.Received(1).InvalidarSesionesAsync(NuevoId, null, Arg.Any<CancellationToken>());
        await _eventos.Received(1).RegistrarAsync(
            new EventoSeguridad(NuevoId, TiposEventoSeguridad.ReseteoClave, UsuarioSistema.Id, Origen), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Resetear_clave_de_un_usuario_que_no_existe_responde_no_encontrado()
    {
        (await _resetear.ExecuteAsync("nadie", Origen, _ct)).FirstError.ShouldBe(Errors.Seguridad.UsuarioNoEncontrado);

        await NoCreoNadaAsync();
    }

    [Fact]
    public void El_origen_dice_quien_corrio_el_comando_y_no_supera_el_largo_de_la_columna()
    {
        OrigenConsola.Describir("OFICINA\\facu", "SERVIDOR1").ShouldBe(Origen);
        OrigenConsola.Describir(new string('u', 500), "SERVIDOR1").Length.ShouldBe(ReglasPermisos.LargoMaximoDetalle);
    }
}
