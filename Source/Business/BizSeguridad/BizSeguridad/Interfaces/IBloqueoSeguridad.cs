namespace BizSeguridad.Interfaces;

/// <summary>
/// Serializa las escrituras que pueden cambiar quién es administrador. Se toma dentro de la transacción del caso de uso
/// y se libera al terminarla: así dos administradores que se quitan el permiso a la vez no dejan el sistema sin ninguno.
/// </summary>
public interface IBloqueoSeguridad
{
    Task BloquearAsync(CancellationToken ct);
}
