using BizCore.Results;

namespace BizEnvases.Interfaces;

/// <summary>Escrituras del envase que no encajan en los puertos genéricos.</summary>
public interface IEnvaseRepository
{
    /// <summary>
    /// Baja lógica, solo si el envase sigue vigente y con la versión que vio la UI.
    /// Si no, devuelve Errors.Generales.RegistroModificado.
    /// </summary>
    Task<Result> SoftDeleteAsync(int userId, int envaseId, byte[] rowVersion, CancellationToken ct);
}
