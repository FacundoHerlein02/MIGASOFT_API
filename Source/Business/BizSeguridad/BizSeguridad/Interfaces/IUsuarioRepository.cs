using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.QueryResults;

namespace BizSeguridad.Interfaces;

/// <summary>Persistencia de los usuarios con sus grupos y sus excepciones. Un usuario dado de baja no existe.</summary>
public interface IUsuarioRepository
{
    /// <summary>
    /// Inserta el usuario (sin clave) con sus grupos y excepciones y devuelve su Id.
    /// Nombre de usuario o email repetidos (índices únicos) → SEG_NOMBRE_USUARIO_EN_USO o SEG_EMAIL_EN_USO.
    /// </summary>
    Task<Result<int>> AddAsync(AltaUsuarioCommand alta, CancellationToken ct);

    /// <summary>
    /// Deja el usuario en el estado del comando, comparando contra su RowVersion: lo que no viene se da de baja.
    /// Si ya no existe o cambió su versión → GEN_REGISTRO_MODIFICADO; email repetido → SEG_EMAIL_EN_USO.
    /// </summary>
    Task<Result> UpdateAsync(ModificacionUsuarioCommand modificacion, CancellationToken ct);

    /// <summary>Baja lógica. Si ya no existe o cambió su versión → GEN_REGISTRO_MODIFICADO.</summary>
    Task<Result> SoftDeleteAsync(int userId, int id, byte[] rowVersion, CancellationToken ct);

    /// <summary>
    /// Invalida todo lo emitido para el usuario: SecurityStamp nuevo y sesiones abiertas revocadas, salvo
    /// <paramref name="salvoSesionId"/> si viene (la sesión que cambió la clave sigue abierta).
    /// </summary>
    Task InvalidarSesionesAsync(int usuarioId, Guid? salvoSesionId, CancellationToken ct);

    /// <summary>
    /// Guarda el hash de la clave nueva y desbloquea al usuario (intentos en cero). Devuelve false si el usuario ya no
    /// existe (se dio de baja en el medio) o, si el comando trae el stamp leído, si el usuario cambió desde entonces.
    /// </summary>
    Task<bool> GuardarClaveAsync(GuardadoClaveCommand guardado, CancellationToken ct);

    /// <summary>Detalle del usuario. 404 si no existe.</summary>
    Task<Result<UsuarioDetalle>> GetDetalleAsync(int id, CancellationToken ct);

    /// <summary>Usuarios vigentes (activos e inactivos, sin SISTEMA) cuyo login, nombre o apellido contiene el texto.</summary>
    Task<IReadOnlyList<UsuarioResumen>> BrowseAsync(string texto, int limite, CancellationToken ct);

    /// <summary>Todo el catálogo de permisos vigentes, visto desde el usuario.</summary>
    Task<IReadOnlyList<PermisoUsuario>> GetPermisosAsync(int id, CancellationToken ct);

    /// <summary>Cómo le llega el permiso a cada usuario activo (sin SISTEMA) que lo tiene por algún lado.</summary>
    Task<IReadOnlyList<AccesoPermiso>> GetAccesosAsync(string codigoPermiso, CancellationToken ct);
}
