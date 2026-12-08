using BizSeguridad.Commands;
using BizSeguridad.QueryResults;

namespace BizSeguridad.Interfaces;

/// <summary>Persistencia del ingreso (intentos y bloqueo del usuario) y de las sesiones abiertas.</summary>
public interface ISesionRepository
{
    /// <summary>El usuario vigente (no dado de baja) con ese nombre; null si no existe.</summary>
    Task<DatosIngreso?> GetDatosIngresoAsync(string nombreUsuario, CancellationToken ct);

    /// <summary>
    /// Suma un intento fallido de forma atómica. Si llega a <paramref name="intentosMaximos"/>, bloquea hasta
    /// <paramref name="bloqueadoHastaUtc"/>, reinicia el contador y devuelve true. Con dos intentos a la vez, solo uno bloquea.
    /// </summary>
    Task<bool> RegistrarIngresoFallidoAsync(int usuarioId, int intentosMaximos, DateTime bloqueadoHastaUtc, CancellationToken ct);

    /// <summary>
    /// Ingreso correcto: reinicia intentos y bloqueo, guarda la fecha y, si viene, el hash nuevo de la clave. Devuelve
    /// false, sin escribir nada, si mientras se verificaba la clave el usuario cambió (su SecurityStamp ya no es
    /// <paramref name="securityStampLeido"/>) o quedó bloqueado: ese ingreso no abre sesión.
    /// </summary>
    Task<bool> RegistrarIngresoAsync(int usuarioId, string? claveHashNueva, Guid securityStampLeido, CancellationToken ct);

    Task AbrirAsync(AperturaSesionCommand apertura, CancellationToken ct);

    /// <summary>La sesión si sigue abierta y sin vencer y su usuario sigue activo; si no, null.</summary>
    Task<SesionVigente?> GetVigenteAsync(Guid sesionId, CancellationToken ct);

    /// <summary>El refresh token con ese hash, esté como esté (usado, revocado o vencido); null si no existe.</summary>
    Task<DatosRenovacion?> GetDatosRenovacionAsync(byte[] refreshTokenHash, CancellationToken ct);

    /// <summary>
    /// Marca usado el token anterior e inserta el nuevo, de forma atómica. Devuelve false, sin escribir nada, si el
    /// anterior ya no estaba vigente (otra renovación lo usó primero, o se revocó o venció): con dos renovaciones
    /// a la vez con el mismo token, solo una rota.
    /// </summary>
    Task<bool> RotarAsync(RotacionSesionCommand rotacion, CancellationToken ct);

    /// <summary>Revoca el token vigente de la sesión (la familia) con <paramref name="motivo"/> (<c>MotivosRevocacion</c>).</summary>
    Task RevocarAsync(Guid sesionId, string motivo, CancellationToken ct);
}
