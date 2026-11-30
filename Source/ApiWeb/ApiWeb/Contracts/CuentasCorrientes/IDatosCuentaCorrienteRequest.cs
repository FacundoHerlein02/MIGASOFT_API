namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>Campos editables comunes al alta y a la modificación, para validarlos con las mismas reglas.</summary>
public interface IDatosCuentaCorrienteRequest
{
    int UserId { get; }

    decimal? LimiteCredito { get; }

    string? Observaciones { get; }
}
