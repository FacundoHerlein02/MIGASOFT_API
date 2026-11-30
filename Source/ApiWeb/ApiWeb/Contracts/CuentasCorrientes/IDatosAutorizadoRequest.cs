namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>Campos comunes al alta y a la modificación de un autorizado, para validarlos con las mismas reglas.</summary>
public interface IDatosAutorizadoRequest
{
    int UserId { get; }

    string? Observaciones { get; }
}
