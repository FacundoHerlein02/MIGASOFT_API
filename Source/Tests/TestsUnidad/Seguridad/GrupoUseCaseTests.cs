using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;
using BizSeguridad.UseCases;
using NSubstitute;

namespace TestsUnidad.Seguridad;

/// <summary>Ramas de la modificación y la baja de grupos: último administrador y baja solo sin usuarios.</summary>
public class GrupoUseCaseTests
{
    private const int Actor = 7;
    private const int GrupoId = 4;
    private static readonly byte[] Version = [1, 2, 3];

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IGrupoRepository _grupos = Substitute.For<IGrupoRepository>();
    private readonly IPermisoRepository _permisos = Substitute.For<IPermisoRepository>();
    private readonly IUsuarioRepository _usuarios = Substitute.For<IUsuarioRepository>();
    private readonly IBloqueoSeguridad _bloqueo = Substitute.For<IBloqueoSeguridad>();
    private readonly UpdateGrupoUseCase _modificacion;
    private readonly DeleteGrupoUseCase _baja;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public GrupoUseCaseTests()
    {
        _modificacion = new UpdateGrupoUseCase(_unitOfWork, _grupos, _bloqueo, new ValidadorAccesos(_grupos, _permisos),
            new GuardiaAdministradores(_usuarios));
        _baja = new DeleteGrupoUseCase(_unitOfWork, _grupos, _bloqueo);

        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Result>>>(), Arg.Any<CancellationToken>())
            .Returns(l => l.Arg<Func<CancellationToken, Task<Result>>>()(l.Arg<CancellationToken>()));
        _permisos.BuscarInexistentesAsync(Arg.Any<IReadOnlyList<int>>(), Arg.Any<CancellationToken>()).Returns([]);
        _grupos.UpdateAsync(Arg.Any<ModificacionGrupoCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
        _grupos.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
        ConUsuarios(0);
    }

    [Fact]
    public async Task Modificar_un_grupo_que_deja_sin_administradores_devuelve_422()
    {
        IReadOnlyList<AccesoPermiso> conAdministrador = [new AccesoPermiso(1, true, null)];
        IReadOnlyList<AccesoPermiso> sinAdministrador = [];
        _usuarios.GetAccesosAsync(CodigosPermiso.UsuariosAdministrar, Arg.Any<CancellationToken>())
            .Returns(conAdministrador, sinAdministrador);

        var resultado = await _modificacion.ExecuteAsync(new ModificacionGrupoCommand(Actor, GrupoId, Version, "Jefes", null, false, []), _ct);

        resultado.Errors.Single().Code.ShouldBe("SEG_ULTIMO_ADMINISTRADOR");
        await _bloqueo.Received(1).BloquearAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Permisos_repetidos_se_rechazan_sin_escribir()
    {
        var resultado = await _modificacion.ExecuteAsync(new ModificacionGrupoCommand(Actor, GrupoId, Version, "Jefes", null, true, [3, 3]), _ct);

        resultado.Errors.Single().Code.ShouldBe("SEG_PERMISO_REPETIDO");
        await _grupos.DidNotReceive().UpdateAsync(Arg.Any<ModificacionGrupoCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task La_baja_vuelve_a_contar_los_usuarios_con_el_bloqueo_tomado()
    {
        // Afuera de la transacción no tenía usuarios; adentro, con el bloqueo, ya tiene uno.
        _grupos.GetDetalleAsync(GrupoId, Arg.Any<CancellationToken>()).Returns(Detalle(0), Detalle(1));

        var resultado = await _baja.ExecuteAsync(new BajaGrupoCommand(Actor, GrupoId, Version), _ct);

        resultado.Errors.Single().Code.ShouldBe("SEG_GRUPO_CON_USUARIOS");
        await _grupos.DidNotReceive().SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>());
        Received.InOrder(() =>
        {
            _grupos.GetDetalleAsync(GrupoId, Arg.Any<CancellationToken>());
            _bloqueo.BloquearAsync(Arg.Any<CancellationToken>());
            _grupos.GetDetalleAsync(GrupoId, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Sin_usuarios_se_da_de_baja()
    {
        (await _baja.ExecuteAsync(new BajaGrupoCommand(Actor, GrupoId, Version), _ct)).IsSuccess.ShouldBeTrue();

        await _grupos.Received(1).SoftDeleteAsync(Actor, GrupoId, Version, Arg.Any<CancellationToken>());
    }

    private void ConUsuarios(int cantidad) =>
        _grupos.GetDetalleAsync(GrupoId, Arg.Any<CancellationToken>()).Returns(Detalle(cantidad));

    private static Result<GrupoDetalle> Detalle(int usuarios) =>
        Result<GrupoDetalle>.Success(new GrupoDetalle(GrupoId, "JEFES", "Jefes", null, true, [], usuarios, Version));
}
